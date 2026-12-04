using System.Data;
using MySqlConnector;

namespace PapelariaApp.Data;

public sealed class DashboardDao
{
    public (int Products, int Customers, decimal TodaySales, int LowStock) ReadSummary()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT
              (SELECT COUNT(*) FROM produtos WHERE ativo = 1) AS produtos,
              (SELECT COUNT(*) FROM clientes) AS clientes,
              (SELECT COALESCE(SUM(total), 0) FROM vendas WHERE data_venda >= CURRENT_DATE()) AS vendas_hoje,
              (SELECT COUNT(*) FROM estoque e JOIN produtos p ON p.id = e.produto_id
               WHERE p.ativo = 1 AND e.quantidade <= p.estoque_minimo) AS estoque_baixo
            """, connection);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            throw new InvalidOperationException("Não foi possível carregar os indicadores do painel.");
        return (reader.GetInt32("produtos"), reader.GetInt32("clientes"),
            reader.GetDecimal("vendas_hoje"), reader.GetInt32("estoque_baixo"));
    }

    public DataTable ReadLowStock()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT p.sku AS SKU, p.nome AS Produto, e.quantidade AS Estoque,
                   p.estoque_minimo AS Mínimo
            FROM produtos p JOIN estoque e ON e.produto_id = p.id
            WHERE p.ativo = 1 AND e.quantidade <= p.estoque_minimo
            ORDER BY e.quantidade, p.nome
            LIMIT 100
            """, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public List<(DateTime Month, decimal Total)> ReadMonthlySales()
    {
        var firstMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var nextMonth = firstMonth.AddMonths(6);
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT DATE_FORMAT(MIN(data_venda), '%Y-%m-01') AS mes, COALESCE(SUM(total), 0) AS total
            FROM vendas
            WHERE data_venda >= @inicio AND data_venda < @fim
            GROUP BY YEAR(data_venda), MONTH(data_venda)
            ORDER BY YEAR(data_venda), MONTH(data_venda)
            """, connection);
        command.Parameters.AddWithValue("@inicio", firstMonth);
        command.Parameters.AddWithValue("@fim", nextMonth);

        var totals = new Dictionary<DateTime, decimal>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                totals.Add(Convert.ToDateTime(reader["mes"]), reader.GetDecimal("total"));
        }

        return Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = firstMonth.AddMonths(offset);
                return (Month: month, Total: totals.TryGetValue(month, out var total) ? total : 0m);
            })
            .ToList();
    }
}
