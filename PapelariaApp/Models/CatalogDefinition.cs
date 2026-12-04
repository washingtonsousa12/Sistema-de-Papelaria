namespace PapelariaApp.Models;

public enum FieldKind
{
    Text,
    Decimal,
    Integer,
    Choice,
    Boolean,
    Password
}

public sealed record CatalogField(
    string Name,
    string Label,
    FieldKind Kind,
    bool Required = false,
    string? LookupSql = null,
    string[]? Choices = null);

public sealed record CatalogDefinition(
    string Title,
    string Table,
    string SelectSql,
    string[] Columns,
    CatalogField[] Fields);

public static class CatalogDefinitions
{
    public static readonly CatalogDefinition[] All =
    [
        new("Clientes", "clientes",
            "SELECT id, nome, documento, email, telefone, endereco FROM clientes ORDER BY nome",
            ["id", "nome", "documento", "email", "telefone", "endereco"],
            [new("nome", "Nome", FieldKind.Text, true), new("documento", "CPF/CNPJ", FieldKind.Text),
             new("email", "E-mail", FieldKind.Text), new("telefone", "Telefone", FieldKind.Text),
             new("endereco", "Endereço", FieldKind.Text)]),
        new("Categorias", "categorias",
            "SELECT id, nome, descricao FROM categorias ORDER BY nome",
            ["id", "nome", "descricao"],
            [new("nome", "Nome", FieldKind.Text, true), new("descricao", "Descrição", FieldKind.Text)]),
        new("Fornecedores", "fornecedores",
            "SELECT id, nome, documento, email, telefone FROM fornecedores ORDER BY nome",
            ["id", "nome", "documento", "email", "telefone"],
            [new("nome", "Nome", FieldKind.Text, true), new("documento", "CNPJ", FieldKind.Text),
             new("email", "E-mail", FieldKind.Text), new("telefone", "Telefone", FieldKind.Text)]),
        new("Produtos", "produtos",
            "SELECT p.id, p.sku, p.nome, p.descricao, c.nome AS categoria, p.preco_venda, p.custo, p.estoque_minimo, p.ativo, p.categoria_id FROM produtos p JOIN categorias c ON c.id = p.categoria_id ORDER BY p.nome",
            ["id", "sku", "nome", "descricao", "categoria", "preco_venda", "custo", "estoque_minimo", "ativo", "categoria_id"],
            [new("sku", "SKU / Código", FieldKind.Text, true), new("nome", "Nome", FieldKind.Text, true),
             new("descricao", "Descrição", FieldKind.Text),
             new("categoria_id", "Categoria", FieldKind.Choice, true, "SELECT id, nome FROM categorias ORDER BY nome"),
             new("preco_venda", "Preço de venda", FieldKind.Decimal, true), new("custo", "Custo", FieldKind.Decimal, true),
             new("estoque_minimo", "Estoque mínimo", FieldKind.Integer, true), new("ativo", "Ativo", FieldKind.Boolean)]),
        new("Usuários", "usuarios",
            "SELECT id, nome_completo, usuario, perfil, ativo FROM usuarios ORDER BY nome_completo",
            ["id", "nome_completo", "usuario", "perfil", "ativo"],
            [new("nome_completo", "Nome completo", FieldKind.Text, true),
             new("usuario", "Usuário", FieldKind.Text, true),
             new("senha_hash", "Senha (preencha para definir/alterar)", FieldKind.Password),
             new("perfil", "Perfil", FieldKind.Choice, true, Choices: ["ADMIN", "VENDEDOR"]),
             new("ativo", "Ativo", FieldKind.Boolean)]),
        new("Promoções", "promocoes",
            "SELECT id, nome, percentual_desconto, inicio, fim, ativo FROM promocoes ORDER BY inicio DESC",
            ["id", "nome", "percentual_desconto", "inicio", "fim", "ativo"],
            [new("nome", "Nome da promoção", FieldKind.Text, true),
             new("percentual_desconto", "Percentual de desconto", FieldKind.Decimal, true),
             new("inicio", "Início", FieldKind.Text, true),
             new("fim", "Fim", FieldKind.Text, true),
             new("ativo", "Ativa", FieldKind.Boolean)]),
        new("Combos e kits", "kits",
            "SELECT id, nome, descricao, preco_venda, ativo FROM kits ORDER BY nome",
            ["id", "nome", "descricao", "preco_venda", "ativo"],
            [new("nome", "Nome do combo / kit", FieldKind.Text, true),
             new("descricao", "Descrição", FieldKind.Text),
             new("preco_venda", "Preço de venda", FieldKind.Decimal, true),
             new("ativo", "Ativo", FieldKind.Boolean)])
    ];
}
