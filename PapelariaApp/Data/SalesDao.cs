using System.Data;
using MySqlConnector;
using PapelariaApp.Models;

namespace PapelariaApp.Data;

public sealed class SalesDao
{
    public DataTable ReadProductOptions()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT p.id, CONCAT(p.sku, ' - ', p.nome,
                         CASE WHEN COALESCE((
                           SELECT MAX(pr.percentual_desconto)
                           FROM promocoes pr JOIN promocao_produto pp ON pp.promocao_id = pr.id
                           WHERE pp.produto_id = p.id AND pr.ativo = 1
                             AND CURRENT_TIMESTAMP BETWEEN pr.inicio AND pr.fim
                         ), 0) > 0
                         THEN CONCAT(' (-', (
                           SELECT MAX(pr.percentual_desconto)
                           FROM promocoes pr JOIN promocao_produto pp ON pp.promocao_id = pr.id
                           WHERE pp.produto_id = p.id AND pr.ativo = 1
                             AND CURRENT_TIMESTAMP BETWEEN pr.inicio AND pr.fim
                         ), '%)')
                         ELSE '' END) AS descricao,
                   ROUND(p.preco_venda * (1 - COALESCE((
                     SELECT MAX(pr.percentual_desconto)
                     FROM promocoes pr JOIN promocao_produto pp ON pp.promocao_id = pr.id
                     WHERE pp.produto_id = p.id AND pr.ativo = 1
                       AND CURRENT_TIMESTAMP BETWEEN pr.inicio AND pr.fim
                   ), 0) / 100), 2) AS preco_venda,
                   e.quantidade
            FROM produtos p JOIN estoque e ON e.produto_id = p.id
            WHERE p.ativo = 1 ORDER BY p.nome
            """, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public DataTable ReadKitOptions()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT k.id, k.nome AS descricao, k.preco_venda,
                   COALESCE(MIN(e.quantidade DIV ik.quantidade), 0) AS quantidade
            FROM kits k
            JOIN itens_kit ik ON ik.kit_id = k.id
            JOIN estoque e ON e.produto_id = ik.produto_id
            WHERE k.ativo = 1
            GROUP BY k.id, k.nome, k.preco_venda
            HAVING COUNT(ik.produto_id) > 0
            ORDER BY k.nome
            """, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public DataTable ReadCustomerOptions()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("SELECT id, nome FROM clientes ORDER BY nome", connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public int CreateSale(int userId, int? customerId, IReadOnlyCollection<SaleLine> lines)
    {
        if (lines.Count == 0)
            throw new InvalidOperationException("Adicione pelo menos um produto à venda.");

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        decimal total = 0;
        var pricedLines = new List<(SaleLine Line, decimal Price)>();

        var uniqueLines = lines.GroupBy(line => line.ProductId)
            .Select(group => group.First() with { Quantity = checked(group.Sum(line => line.Quantity)) });
        foreach (var line in uniqueLines)
        {
            using var stockCommand = new MySqlCommand("""
                SELECT p.preco_venda, e.quantidade
                FROM produtos p JOIN estoque e ON e.produto_id = p.id
                WHERE p.id = @produto AND p.ativo = 1 FOR UPDATE
                """, connection, transaction);
            stockCommand.Parameters.AddWithValue("@produto", line.ProductId);
            using var reader = stockCommand.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException($"O produto '{line.ProductName}' não está disponível.");
            var price = reader.GetDecimal("preco_venda");
            var stock = reader.GetInt32("quantidade");
            reader.Close();

            if (line.Quantity <= 0 || stock < line.Quantity)
                throw new InvalidOperationException(
                    $"Estoque insuficiente para '{line.ProductName}'. Disponível: {stock}.");

            total += price * line.Quantity;
            pricedLines.Add((line, price));
        }

        using var saleCommand = new MySqlCommand("""
            INSERT INTO vendas (cliente_id, usuario_id, subtotal, desconto, total)
            VALUES (@cliente, @usuario, @subtotal, 0, @total)
            """, connection, transaction);
        saleCommand.Parameters.AddWithValue("@cliente", customerId.HasValue ? customerId.Value : DBNull.Value);
        saleCommand.Parameters.AddWithValue("@usuario", userId);
        saleCommand.Parameters.AddWithValue("@subtotal", total);
        saleCommand.Parameters.AddWithValue("@total", total);
        saleCommand.ExecuteNonQuery();
        var saleId = checked((int)saleCommand.LastInsertedId);

        foreach (var (line, price) in pricedLines)
        {
            using var item = new MySqlCommand("""
                INSERT INTO itens_venda (venda_id, produto_id, quantidade, preco_unitario, desconto, total)
                VALUES (@venda, @produto, @quantidade, @preco, 0, @total)
                """, connection, transaction);
            item.Parameters.AddWithValue("@venda", saleId);
            item.Parameters.AddWithValue("@produto", line.ProductId);
            item.Parameters.AddWithValue("@quantidade", line.Quantity);
            item.Parameters.AddWithValue("@preco", price);
            item.Parameters.AddWithValue("@total", price * line.Quantity);
            item.ExecuteNonQuery();

            using var updateStock = new MySqlCommand(
                "UPDATE estoque SET quantidade = quantidade - @quantidade WHERE produto_id = @produto",
                connection, transaction);
            updateStock.Parameters.AddWithValue("@quantidade", line.Quantity);
            updateStock.Parameters.AddWithValue("@produto", line.ProductId);
            updateStock.ExecuteNonQuery();

            using var movement = new MySqlCommand("""
                INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo)
                VALUES (@produto, @usuario, 'SAIDA', @quantidade, @motivo)
                """, connection, transaction);
            movement.Parameters.AddWithValue("@produto", line.ProductId);
            movement.Parameters.AddWithValue("@usuario", userId);
            movement.Parameters.AddWithValue("@quantidade", line.Quantity);
            movement.Parameters.AddWithValue("@motivo", $"Venda #{saleId}");
            movement.ExecuteNonQuery();
        }

        transaction.Commit();
        return saleId;
    }

    public int CreateSaleWithPromotions(int userId, int? customerId, IReadOnlyCollection<SaleLine> lines)
    {
        if (lines.Count == 0)
            throw new InvalidOperationException("Adicione pelo menos um produto ou kit à venda.");

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        decimal subtotal = 0;
        decimal desconto = 0;
        var pricedLines = new List<(SaleLine Line, decimal UnitPrice, decimal LineDiscount)>();

        foreach (var line in lines)
        {
            if (line.KitId.HasValue)
            {
                using var kit = new MySqlCommand(
                    "SELECT preco_venda FROM kits WHERE id = @kit AND ativo = 1",
                    connection, transaction);
                kit.Parameters.AddWithValue("@kit", line.KitId.Value);
                var priceValue = kit.ExecuteScalar();
                if (priceValue is null)
                    throw new InvalidOperationException($"O kit '{line.ProductName}' não está disponível.");
                var price = Convert.ToDecimal(priceValue);
                pricedLines.Add((line, price, 0));
                subtotal += price * line.Quantity;
            }
            else
            {
                using var product = new MySqlCommand("""
                    SELECT p.preco_venda, e.quantidade,
                           COALESCE((SELECT MAX(pr.percentual_desconto)
                                    FROM promocoes pr
                                    JOIN promocao_produto pp ON pp.promocao_id = pr.id
                                    WHERE pp.produto_id = p.id AND pr.ativo = 1
                                      AND CURRENT_TIMESTAMP BETWEEN pr.inicio AND pr.fim), 0) AS percentual
                    FROM produtos p JOIN estoque e ON e.produto_id = p.id
                    WHERE p.id = @produto AND p.ativo = 1 FOR UPDATE
                    """, connection, transaction);
                product.Parameters.AddWithValue("@produto", line.ProductId);
                using var reader = product.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException($"O produto '{line.ProductName}' não está disponível.");
                var regularPrice = reader.GetDecimal("preco_venda");
                var stock = reader.GetInt32("quantidade");
                var percent = reader.GetDecimal("percentual");
                reader.Close();
                if (stock < line.Quantity)
                    throw new InvalidOperationException($"Estoque insuficiente para '{line.ProductName}'. Disponível: {stock}.");
                var lineDiscount = Math.Round(regularPrice * percent / 100, 2) * line.Quantity;
                var price = regularPrice - Math.Round(regularPrice * percent / 100, 2);
                subtotal += regularPrice * line.Quantity;
                desconto += lineDiscount;
                pricedLines.Add((line, price, lineDiscount));
            }
        }

        using var sale = new MySqlCommand("""
            INSERT INTO vendas (cliente_id, usuario_id, subtotal, desconto, total)
            VALUES (@cliente, @usuario, @subtotal, @desconto, @total)
            """, connection, transaction);
        sale.Parameters.AddWithValue("@cliente", customerId.HasValue ? customerId.Value : DBNull.Value);
        sale.Parameters.AddWithValue("@usuario", userId);
        sale.Parameters.AddWithValue("@subtotal", subtotal);
        sale.Parameters.AddWithValue("@desconto", desconto);
        sale.Parameters.AddWithValue("@total", subtotal - desconto);
        sale.ExecuteNonQuery();
        var saleId = checked((int)sale.LastInsertedId);

        foreach (var (line, price, lineDiscount) in pricedLines)
        {
            if (line.KitId.HasValue)
            {
                using var components = new MySqlCommand("""
                    SELECT ik.produto_id, ik.quantidade, p.nome, e.quantidade AS estoque
                    FROM itens_kit ik JOIN produtos p ON p.id = ik.produto_id
                    JOIN estoque e ON e.produto_id = ik.produto_id
                    WHERE ik.kit_id = @kit FOR UPDATE
                    """, connection, transaction);
                components.Parameters.AddWithValue("@kit", line.KitId.Value);
                using var reader = components.ExecuteReader();
                var kitComponents = new List<(int ProductId, int Quantity, int Stock)>();
                while (reader.Read())
                    kitComponents.Add((reader.GetInt32("produto_id"), reader.GetInt32("quantidade"),
                        reader.GetInt32("estoque")));
                reader.Close();

                foreach (var component in kitComponents)
                {
                    var needed = component.Quantity * line.Quantity;
                    if (component.Stock < needed)
                        throw new InvalidOperationException($"Estoque insuficiente para os componentes do kit '{line.ProductName}'.");
                }

                using var item = new MySqlCommand("""
                    INSERT INTO itens_venda (venda_id, produto_id, kit_id, quantidade, preco_unitario, desconto, total)
                    VALUES (@venda, NULL, @kit, @quantidade, @preco, 0, @total)
                    """, connection, transaction);
                item.Parameters.AddWithValue("@venda", saleId);
                item.Parameters.AddWithValue("@kit", line.KitId.Value);
                item.Parameters.AddWithValue("@quantidade", line.Quantity);
                item.Parameters.AddWithValue("@preco", price);
                item.Parameters.AddWithValue("@total", price * line.Quantity);
                item.ExecuteNonQuery();
                foreach (var component in kitComponents)
                    RegisterStockOut(connection, transaction, component.ProductId,
                        component.Quantity * line.Quantity, userId, saleId);
            }
            else
            {
                using var item = new MySqlCommand("""
                    INSERT INTO itens_venda (venda_id, produto_id, kit_id, quantidade, preco_unitario, desconto, total)
                    VALUES (@venda, @produto, NULL, @quantidade, @preco, @desconto, @total)
                    """, connection, transaction);
                item.Parameters.AddWithValue("@venda", saleId);
                item.Parameters.AddWithValue("@produto", line.ProductId);
                item.Parameters.AddWithValue("@quantidade", line.Quantity);
                item.Parameters.AddWithValue("@preco", price);
                item.Parameters.AddWithValue("@desconto", lineDiscount);
                item.Parameters.AddWithValue("@total", price * line.Quantity);
                item.ExecuteNonQuery();
                RegisterStockOut(connection, transaction, line.ProductId, line.Quantity, userId, saleId);
            }
        }

        using var audit = new MySqlCommand("""
            INSERT INTO auditoria (usuario_id, operacao, entidade, registro_id, detalhes)
            VALUES (@usuario, 'CRIAR', 'vendas', @registro, @detalhes)
            """, connection, transaction);
        audit.Parameters.AddWithValue("@usuario", userId);
        audit.Parameters.AddWithValue("@registro", saleId.ToString());
        audit.Parameters.AddWithValue("@detalhes", $"Venda registrada com desconto de {desconto:C}");
        audit.ExecuteNonQuery();

        transaction.Commit();
        return saleId;
    }

    private static void RegisterStockOut(MySqlConnection connection, MySqlTransaction transaction,
        int productId, int quantity, int userId, int saleId)
    {
        using var stock = new MySqlCommand(
            "UPDATE estoque SET quantidade = quantidade - @quantidade WHERE produto_id = @produto",
            connection, transaction);
        stock.Parameters.AddWithValue("@quantidade", quantity);
        stock.Parameters.AddWithValue("@produto", productId);
        stock.ExecuteNonQuery();

        using var movement = new MySqlCommand("""
            INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo)
            VALUES (@produto, @usuario, 'SAIDA', @quantidade, @motivo)
            """, connection, transaction);
        movement.Parameters.AddWithValue("@produto", productId);
        movement.Parameters.AddWithValue("@usuario", userId);
        movement.Parameters.AddWithValue("@quantidade", quantity);
        movement.Parameters.AddWithValue("@motivo", $"Venda #{saleId}");
        movement.ExecuteNonQuery();
    }

    public DataTable ReadHistory(DateTime? from, DateTime? through)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT v.id AS Venda, v.data_venda AS Data, COALESCE(c.nome, 'Consumidor não identificado') AS Cliente,
                   u.nome_completo AS Vendedor, v.total AS Total,
                   COUNT(iv.id) AS Itens,
                   COALESCE(GROUP_CONCAT(DISTINCT
                     CONCAT(
                       COALESCE(p.nome, k.nome),
                       ' (',
                       iv.quantidade,
                       'x)'
                     ) SEPARATOR '; '), '') AS Descricao
            FROM vendas v
            LEFT JOIN clientes c ON c.id = v.cliente_id
            JOIN usuarios u ON u.id = v.usuario_id
            LEFT JOIN itens_venda iv ON iv.venda_id = v.id
            LEFT JOIN produtos p ON p.id = iv.produto_id
            LEFT JOIN kits k ON k.id = iv.kit_id
            WHERE (@inicio IS NULL OR v.data_venda >= @inicio)
              AND (@fim IS NULL OR v.data_venda < @fim)
            GROUP BY v.id, v.data_venda, c.nome, u.nome_completo, v.total,
                     p.nome, k.nome, iv.quantidade
            ORDER BY v.data_venda DESC
            LIMIT 1000
            """, connection);
        command.Parameters.AddWithValue("@inicio", from.HasValue ? from.Value.Date : DBNull.Value);
        command.Parameters.AddWithValue("@fim", through.HasValue ? through.Value.Date.AddDays(1) : DBNull.Value);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }
}
