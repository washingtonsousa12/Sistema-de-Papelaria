# Modelagem do Sistema de Papelaria

## Escopo

O banco `papelaria_db` foi normalizado para separar dados cadastrais, catálogo, estoque, operações de venda/compra e promoções. As chaves primárias são numéricas; relacionamentos usam chaves estrangeiras InnoDB. Valores financeiros usam `DECIMAL(12,2)` e datas são geradas pelo banco quando aplicável.

## Entidades e atributos principais

| Entidade | Chave primária | Atributos principais |
|---|---|---|
| usuários | `id` | nome completo, usuário único, hash de senha, perfil, ativo |
| clientes | `id` | nome, documento, e-mail, telefone, endereço |
| categorias | `id` | nome único, descrição |
| fornecedores | `id` | nome, documento, e-mail, telefone |
| produtos | `id` | categoria, SKU único, nome, descrição, preço, custo, estoque mínimo, ativo |
| estoque | `produto_id` | quantidade atual e instante de atualização |
| movimentações de estoque | `id` | produto, usuário, tipo, quantidade, motivo e data |
| vendas | `id` | cliente opcional, usuário, status, subtotal, desconto, total e data |
| itens de venda | `id` | venda, produto, quantidade, preço unitário, desconto, total |
| fornecedores de produtos | `fornecedor_id` + `produto_id` | código do fornecedor e custo atual |
| pedidos de compra | `id` | fornecedor, usuário, status e data |
| itens de pedido de compra | `id` | pedido, produto, quantidade e valores |
| promoções | `id` | nome único, percentual, período e situação |
| produtos de promoção | `promocao_id` + `produto_id` | associação entre promoção e produto |
| combos e kits | `id` | nome, descrição, preço e situação |
| itens do kit | `kit_id` + `produto_id` | quantidade de cada componente |
| auditoria | `id` | usuário, operação, entidade, registro, detalhes e data |

O script físico com todos os tipos, índices, restrições `CHECK`, chaves estrangeiras e dados demonstrativos está em `database/papelaria_db.sql`.

## Relacionamentos e cardinalidades

| Relação | Cardinalidade | Implementação |
|---|---|---|
| categoria — produto | 1:N | `produtos.categoria_id` obrigatório |
| cliente — venda | 1:N | `vendas.cliente_id` opcional; excluir cliente preserva venda com cliente nulo |
| usuário — venda | 1:N | `vendas.usuario_id` obrigatório |
| venda — produto | N:N | `itens_venda` registra quantidade e preço histórico |
| fornecedor — produto | N:N | `fornecedor_produto` guarda código e custo por fornecedor |
| produto — estoque | 1:1 | `estoque.produto_id` é PK e FK |
| produto — movimentação | 1:N | `movimentacoes_estoque.produto_id` |
| usuário — movimentação | 1:N | `movimentacoes_estoque.usuario_id` |
| fornecedor — pedido de compra | 1:N | `pedidos_compra.fornecedor_id` |
| pedido de compra — produto | N:N | `itens_pedido_compra` |
| promoção — produto | N:N | `promocao_produto` |
| kit — produto | N:N | `itens_kit` informa a quantidade de cada componente |
| venda — kit | 1:N | `itens_venda.kit_id` com produto nulo |
| usuário — auditoria | 1:N | `auditoria.usuario_id` opcional |

## MER

```mermaid
erDiagram
    CATEGORIAS ||--o{ PRODUTOS : classifica
    PRODUTOS ||--|| ESTOQUE : possui
    PRODUTOS ||--o{ MOVIMENTACOES_ESTOQUE : movimenta
    USUARIOS ||--o{ MOVIMENTACOES_ESTOQUE : registra
    CLIENTES o|--o{ VENDAS : realiza
    USUARIOS ||--o{ VENDAS : atende
    VENDAS ||--|{ ITENS_VENDA : contem
    PRODUTOS ||--o{ ITENS_VENDA : vendido
    FORNECEDORES ||--o{ FORNECEDOR_PRODUTO : fornece
    PRODUTOS ||--o{ FORNECEDOR_PRODUTO : adquirido
    FORNECEDORES ||--o{ PEDIDOS_COMPRA : recebe
    USUARIOS ||--o{ PEDIDOS_COMPRA : cria
    PEDIDOS_COMPRA ||--|{ ITENS_PEDIDO_COMPRA : contem
    PRODUTOS ||--o{ ITENS_PEDIDO_COMPRA : comprado
    PROMOCOES ||--o{ PROMOCAO_PRODUTO : abrange
    PRODUTOS ||--o{ PROMOCAO_PRODUTO : participa
    KITS ||--|{ ITENS_KIT : compoe
    PRODUTOS ||--o{ ITENS_KIT : componente
    VENDAS ||--o{ ITENS_VENDA : contem
    KITS o|--o{ ITENS_VENDA : vendido
    USUARIOS o|--o{ AUDITORIA : registra
```

## Decisões de modelagem

1. **Relacionamentos N:N explícitos:** venda/produto, fornecedor/produto e promoção/produto usam tabelas associativas. Pedido de compra/produto também é resolvido por `itens_pedido_compra`.
2. **Preço histórico na operação:** itens de venda guardam preço unitário e total no momento da compra, sem depender de alterações futuras no preço do cadastro.
3. **Estoque separado do cadastro:** a quantidade atual é mantida em `estoque`; cada alteração gera uma linha de histórico. A venda atualiza saldo, itens e movimento dentro da mesma transação.
4. **Concorrência:** a finalização da venda bloqueia as linhas de estoque com `SELECT ... FOR UPDATE`, verifica disponibilidade e só então confirma todas as alterações.
5. **Segurança:** a senha não é armazenada em texto puro; o aplicativo usa PBKDF2 com salt aleatório. A conexão pode ser configurada por variável de ambiente.
6. **Integridade referencial:** cadastros associados a vendas/movimentações não podem ser apagados por acidente; restrições e mensagens orientam o operador.
7. **Promoções:** promoções têm período e percentual; o preço aplicado considera a promoção ativa no instante da venda e o desconto unitário é registrado no item.
8. **Combos e kits:** a composição é armazenada em `itens_kit`; a venda valida todos os componentes e baixa uma quantidade proporcional no estoque.
9. **Auditoria:** vendas e movimentações de estoque geram registros em `auditoria`, preservando usuário, operação, entidade e descrição.

## Regras relevantes

- Quantidade movimentada deve ser positiva; entradas adicionam e saídas subtraem do saldo.
- A aplicação impede saldo negativo tanto em movimentações manuais como na venda.
- O total da venda é calculado pelos preços vigentes no servidor no momento da confirmação.
- O limite de estoque baixo é configurável por produto em `estoque_minimo`.
- Uma venda aceita cliente nulo para consumidor não identificado.
- O relatório de vendas apresenta uma descrição consolidada dos produtos/kits vendidos e suas quantidades.
