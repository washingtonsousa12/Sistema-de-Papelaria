using MySqlConnector;
using PapelariaApp.Models;

namespace PapelariaApp.Data;

public sealed class AuthDao
{
    public void EnsureInitialAdmin()
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand("SELECT COUNT(*) FROM usuarios", connection);
        if (Convert.ToInt32(command.ExecuteScalar()) != 0)
            return;

        using var insert = new MySqlCommand(
            "INSERT INTO usuarios (nome_completo, usuario, senha_hash, perfil, ativo) VALUES (@nome, @usuario, @senha, 'ADMIN', 1)",
            connection);
        insert.Parameters.AddWithValue("@nome", "Administrador");
        insert.Parameters.AddWithValue("@usuario", "admin");
        insert.Parameters.AddWithValue("@senha", PasswordHasher.Hash("Admin@123"));
        insert.ExecuteNonQuery();
    }

    public User? Authenticate(string username, string password)
    {
        using var connection = Database.OpenConnection();
        using var command = new MySqlCommand(
            "SELECT id, nome_completo, usuario, senha_hash, perfil FROM usuarios WHERE usuario = @usuario AND ativo = 1",
            connection);
        command.Parameters.AddWithValue("@usuario", username.Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read() || !PasswordHasher.Verify(password, reader.GetString("senha_hash")))
            return null;

        return new User(reader.GetInt32("id"), reader.GetString("nome_completo"),
            reader.GetString("usuario"), reader.GetString("perfil"));
    }
}
