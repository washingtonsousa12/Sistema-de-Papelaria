using System.Data;
using MySqlConnector;

namespace PapelariaApp.Data;

public sealed class StockDao
{
    public DataTable ReadInventory(string? categoryName = null, bool lowOnly = false)
    {
        using var connection = Database.OpenConnection();
        var sql = """
            SELECT p.id, p.sku AS SKU, p.nome AS Produto, c.nome AS Categoria,
                   e.quantidade AS Estoque, p.estoque_minimo AS Mínimo,
                   CASE WHEN e.quantidade <= p.estoque_minimo THEN 'SIM' ELSE 'NÃO' END AS EstoqueBaixo
            FROM produtos p
            JOIN categorias c ON c.id = p.categoria_id
            JOIN estoque e ON e.produto_id = p.id
            WHERE p.ativo = 1
            """;
        if (!string.IsNullOrWhiteSpace(categoryName))
            sql += " AND c.nome = @categoria";
        if (lowOnly)
            sql += " AND e.quantidade <= p.estoque_minimo";
        sql += " ORDER BY p.nome";
        using var command = new MySqlCommand(sql, connection);
        if (!string.IsNullOrWhiteSpace(categoryName))
            command.Parameters.AddWithValue("@categoria", categoryName);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public DataTable ReadMovements()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT m.id, m.data_movimentacao AS Data, p.nome AS Produto,
                   m.tipo AS Tipo, m.quantidade AS Quantidade, m.motivo AS Motivo,
                   u.usuario AS Usuário
            FROM movimentacoes_estoque m
            JOIN produtos p ON p.id = m.produto_id
            JOIN usuarios u ON u.id = m.usuario_id
            ORDER BY m.data_movimentacao DESC
            LIMIT 200
            """, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public DataTable ReadProductOptions()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT p.id, CONCAT(p.sku, ' - ', p.nome, ' (estoque: ', e.quantidade, ')') AS descricao
            FROM produtos p JOIN estoque e ON e.produto_id = p.id
            WHERE p.ativo = 1 ORDER BY p.nome
            """, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public void RegisterMovement(int productId, int userId, string type, int quantity, string reason)
    {
        if (quantity <= 0)
            throw new InvalidOperationException("A quantidade deve ser maior que zero.");
        if (type is not ("ENTRADA" or "SAIDA"))
            throw new InvalidOperationException("O tipo de movimentação deve ser ENTRADA ou SAIDA.");

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var lockCommand = new MySqlCommand(
            "SELECT quantidade FROM estoque WHERE produto_id = @produto FOR UPDATE", connection, transaction);
        lockCommand.Parameters.AddWithValue("@produto", productId);
        var current = Convert.ToInt32(lockCommand.ExecuteScalar()
            ?? throw new InvalidOperationException("O produto não possui registro de estoque."));
        var next = type == "ENTRADA" ? current + quantity : current - quantity;
        if (next < 0)
            throw new InvalidOperationException($"Estoque insuficiente. Saldo atual: {current}.");

        using var update = new MySqlCommand(
            "UPDATE estoque SET quantidade = @quantidade WHERE produto_id = @produto", connection, transaction);
        update.Parameters.AddWithValue("@quantidade", next);
        update.Parameters.AddWithValue("@produto", productId);
        update.ExecuteNonQuery();

        using var insert = new MySqlCommand("""
            INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo)
            VALUES (@produto, @usuario, @tipo, @quantidade, @motivo)
            """, connection, transaction);
        insert.Parameters.AddWithValue("@produto", productId);
        insert.Parameters.AddWithValue("@usuario", userId);
        insert.Parameters.AddWithValue("@tipo", type);
        insert.Parameters.AddWithValue("@quantidade", quantity);
        insert.Parameters.AddWithValue("@motivo", reason.Trim());
        insert.ExecuteNonQuery();

        using var audit = new MySqlCommand("""
            INSERT INTO auditoria (usuario_id, operacao, entidade, registro_id, detalhes)
            VALUES (@usuario, 'MOVIMENTAR', 'estoque', @registro, @detalhes)
            """, connection, transaction);
        audit.Parameters.AddWithValue("@usuario", userId);
        audit.Parameters.AddWithValue("@registro", productId.ToString());
        audit.Parameters.AddWithValue("@detalhes", $"{type}: {quantity} unidade(s). Motivo: {reason.Trim()}");
        audit.ExecuteNonQuery();
        transaction.Commit();
    }
}
