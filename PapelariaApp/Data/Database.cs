using MySqlConnector;

namespace PapelariaApp.Data;

public static class Database
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("PAPELARIA_CONNECTION_STRING")
        ?? "Server=localhost;Port=3308;Database=papelaria_db;User ID=root;Password=SUA_SENHA;";

    public static MySqlConnection OpenConnection()
    {
        var connection = new MySqlConnection(ConnectionString);
        connection.Open();
        EnsureCompatibilitySchema(connection);
        return connection;
    }

    private static void EnsureCompatibilitySchema(MySqlConnection connection)
    {
        using var kits = new MySqlCommand("""
            CREATE TABLE IF NOT EXISTS kits (
              id INT UNSIGNED NOT NULL AUTO_INCREMENT,
              nome VARCHAR(120) NOT NULL,
              descricao VARCHAR(255) NULL,
              preco_venda DECIMAL(12,2) NOT NULL,
              ativo BOOLEAN NOT NULL DEFAULT TRUE,
              criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
              PRIMARY KEY (id),
              UNIQUE KEY uq_kits_nome (nome),
              CONSTRAINT ck_kits_preco CHECK (preco_venda >= 0)
            ) ENGINE=InnoDB
            """, connection);
        kits.ExecuteNonQuery();

        using var kitItems = new MySqlCommand("""
            CREATE TABLE IF NOT EXISTS itens_kit (
              kit_id INT UNSIGNED NOT NULL,
              produto_id INT UNSIGNED NOT NULL,
              quantidade INT UNSIGNED NOT NULL,
              PRIMARY KEY (kit_id, produto_id),
              CONSTRAINT fk_itens_kit_kit FOREIGN KEY (kit_id)
                REFERENCES kits (id) ON UPDATE CASCADE ON DELETE CASCADE,
              CONSTRAINT fk_itens_kit_produto FOREIGN KEY (produto_id)
                REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE RESTRICT,
              CONSTRAINT ck_itens_kit_quantidade CHECK (quantidade > 0)
            ) ENGINE=InnoDB
            """, connection);
        kitItems.ExecuteNonQuery();

        using var audit = new MySqlCommand("""
            CREATE TABLE IF NOT EXISTS auditoria (
              id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
              usuario_id INT UNSIGNED NULL,
              operacao VARCHAR(30) NOT NULL,
              entidade VARCHAR(80) NOT NULL,
              registro_id VARCHAR(80) NULL,
              detalhes VARCHAR(1000) NULL,
              data_operacao TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
              PRIMARY KEY (id),
              KEY idx_auditoria_data (data_operacao),
              KEY idx_auditoria_usuario (usuario_id),
              CONSTRAINT fk_auditoria_usuario FOREIGN KEY (usuario_id)
                REFERENCES usuarios (id) ON UPDATE CASCADE ON DELETE SET NULL
            ) ENGINE=InnoDB
            """, connection);
        audit.ExecuteNonQuery();

        using var columnCheck = new MySqlCommand("""
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = 'itens_venda'
              AND COLUMN_NAME = 'kit_id'
            """, connection);
        if (Convert.ToInt32(columnCheck.ExecuteScalar()) == 0)
        {
            using var addColumn = new MySqlCommand(
                "ALTER TABLE itens_venda ADD COLUMN kit_id INT UNSIGNED NULL AFTER produto_id",
                connection);
            addColumn.ExecuteNonQuery();
        }

        using var kitIndexCheck = new MySqlCommand("""
            SELECT COUNT(*)
            FROM information_schema.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = 'itens_venda'
              AND INDEX_NAME = 'idx_itens_venda_kit'
            """, connection);
        if (Convert.ToInt32(kitIndexCheck.ExecuteScalar()) == 0)
        {
            using var addIndex = new MySqlCommand(
                "ALTER TABLE itens_venda ADD INDEX idx_itens_venda_kit (kit_id)",
                connection);
            addIndex.ExecuteNonQuery();
        }

        using var nullableProduct = new MySqlCommand(
            "ALTER TABLE itens_venda MODIFY produto_id INT UNSIGNED NULL",
            connection);
        nullableProduct.ExecuteNonQuery();

        using var kitFkCheck = new MySqlCommand("""
            SELECT COUNT(*)
            FROM information_schema.TABLE_CONSTRAINTS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = 'itens_venda'
              AND CONSTRAINT_NAME = 'fk_itens_venda_kit'
            """, connection);
        if (Convert.ToInt32(kitFkCheck.ExecuteScalar()) == 0)
        {
            using var addKitFk = new MySqlCommand("""
                ALTER TABLE itens_venda
                ADD CONSTRAINT fk_itens_venda_kit
                FOREIGN KEY (kit_id) REFERENCES kits (id)
                ON UPDATE CASCADE ON DELETE RESTRICT
                """, connection);
            addKitFk.ExecuteNonQuery();
        }

        using var seedKit = new MySqlCommand("""
            INSERT IGNORE INTO kits (nome, descricao, preco_venda, ativo)
            VALUES ('Kit estudante', 'Caderno, caneta, lápis e borracha', 34.90, TRUE),
                   ('Kit escrita', 'Caneta, lápis e borracha', 5.50, TRUE)
            """, connection);
        seedKit.ExecuteNonQuery();

        using var seedKitItems = new MySqlCommand("""
            INSERT IGNORE INTO itens_kit (kit_id, produto_id, quantidade)
            SELECT k.id, p.id,
              CASE
                WHEN k.nome = 'Kit estudante' AND p.sku = 'ESC-002' THEN 2
                WHEN k.nome = 'Kit estudante' AND p.sku = 'ESC-003' THEN 2
                WHEN k.nome = 'Kit estudante' AND p.sku = 'ESC-008' THEN 1
                WHEN k.nome = 'Kit estudante' AND p.sku = 'ESC-001' THEN 1
                WHEN k.nome = 'Kit escrita' AND p.sku = 'ESC-002' THEN 2
                WHEN k.nome = 'Kit escrita' AND p.sku = 'ESC-003' THEN 2
                WHEN k.nome = 'Kit escrita' AND p.sku = 'ESC-008' THEN 1
              END
            FROM kits k
            JOIN produtos p ON
              (k.nome = 'Kit estudante' AND p.sku IN ('ESC-001','ESC-002','ESC-003','ESC-008'))
              OR (k.nome = 'Kit escrita' AND p.sku IN ('ESC-002','ESC-003','ESC-008'))
            """, connection);
        seedKitItems.ExecuteNonQuery();
    }
}
