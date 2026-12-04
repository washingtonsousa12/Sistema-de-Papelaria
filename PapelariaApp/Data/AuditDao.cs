using System.Data;
using MySqlConnector;

namespace PapelariaApp.Data;

public sealed class AuditDao
{
    public DataTable Read(DateTime? from, DateTime? through)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("""
            SELECT a.id AS ID, a.data_operacao AS Data, COALESCE(u.usuario, 'Sistema') AS Usuário,
                   a.operacao AS Operação, a.entidade AS Entidade, a.registro_id AS Registro,
                   a.detalhes AS Detalhes
            FROM auditoria a
            LEFT JOIN usuarios u ON u.id = a.usuario_id
            WHERE (@inicio IS NULL OR a.data_operacao >= @inicio)
              AND (@fim IS NULL OR a.data_operacao < @fim)
            ORDER BY a.data_operacao DESC
            LIMIT 2000
            """, connection);
        command.Parameters.AddWithValue("@inicio", from.HasValue ? from.Value.Date : DBNull.Value);
        command.Parameters.AddWithValue("@fim", through.HasValue ? through.Value.Date.AddDays(1) : DBNull.Value);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }
}
