using System.Data;
using MySqlConnector;
using PapelariaApp.Models;

namespace PapelariaApp.Data;

public sealed class CatalogDao
{
    public DataTable Read(CatalogDefinition definition, string? search = null)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand(definition.SelectSql, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var view = table.DefaultView;
            var safeSearch = search.Replace("'", "''");
            var searchableColumns = table.Columns.Cast<DataColumn>()
                .Where(column => column.DataType == typeof(string))
                .Select(column => $"CONVERT([{column.ColumnName}], 'System.String') LIKE '%{safeSearch}%'")
                .ToArray();
            if (searchableColumns.Length > 0)
                view.RowFilter = string.Join(" OR ", searchableColumns);
            return view.ToTable();
        }

        return table;
    }

    public void Save(CatalogDefinition definition, int? id, IReadOnlyDictionary<string, object?> values)
    {
        var fields = definition.Fields
            .Where(field => !(field.Kind == FieldKind.Password && string.IsNullOrWhiteSpace(Convert.ToString(values[field.Name]))))
            .ToArray();
        if (definition.Table == "usuarios" && id is null &&
            fields.All(field => field.Name != "senha_hash"))
            throw new InvalidOperationException("Informe uma senha para o novo usuário.");

        using var connection = Database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        var parameters = fields.Select((field, index) => $"@v{index}").ToArray();
        var sql = id is null
            ? $"INSERT INTO {definition.Table} ({string.Join(", ", fields.Select(field => field.Name))}) VALUES ({string.Join(", ", parameters)})"
            : $"UPDATE {definition.Table} SET {string.Join(", ", fields.Select((field, index) => $"{field.Name} = {parameters[index]}"))} WHERE id = @id";
        using var command = new MySqlCommand(sql, connection, transaction);
        for (var index = 0; index < fields.Length; index++)
            command.Parameters.AddWithValue(parameters[index], values[fields[index].Name] ?? DBNull.Value);
        if (id.HasValue)
            command.Parameters.AddWithValue("@id", id.Value);
        command.ExecuteNonQuery();

        if (definition.Table == "produtos" && id is null)
        {
            using var stock = new MySqlCommand("INSERT INTO estoque (produto_id, quantidade) VALUES (LAST_INSERT_ID(), 0)", connection, transaction);
            stock.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public bool Delete(CatalogDefinition definition, int id)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand($"DELETE FROM {definition.Table} WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        int affected;
        try
        {
            affected = command.ExecuteNonQuery();
        }
        catch (MySqlException exception) when (definition.Table == "usuarios" && exception.Number == 1451)
        {
            using var deactivate = new MySqlCommand(
                "UPDATE usuarios SET ativo = 0 WHERE id = @id", connection);
            deactivate.Parameters.AddWithValue("@id", id);
            if (deactivate.ExecuteNonQuery() == 0)
                throw new InvalidOperationException("O usuário selecionado não foi encontrado.");
            return true;
        }

        if (affected == 0)
            throw new InvalidOperationException("O registro selecionado não foi encontrado.");
        return false;
    }

    public DataTable ReadLookup(string sql)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand(sql, connection);
        var table = new DataTable();
        using var reader = command.ExecuteReader();
        table.Load(reader);
        return table;
    }
}
