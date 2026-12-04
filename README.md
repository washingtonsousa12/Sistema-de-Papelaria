# Papelaria — Sistema de Gestão

Aplicação desktop para administrar uma papelaria: clientes, fornecedores, categorias, produtos, estoque e vendas. O projeto foi desenvolvido em C# Windows Forms com persistência MySQL e separação entre interface, modelos e DAOs.

## Objetivo

Consolidar modelagem relacional, SQL/MySQL, programação orientada a objetos, CRUDs, relacionamentos, acesso a dados, transações, controle de estoque e relatórios em uma aplicação desktop executável.

## Tecnologias

- C# e .NET 8
- Windows Forms
- MySQL 8.0+
- MySqlConnector 2.6.1
- SQL parametrizado e transações InnoDB

## Estrutura

```text
PapelariaApp/       Aplicação Windows Forms
  Data/             Conexão, autenticação e DAOs
  Models/           Modelos e definições de catálogo
  UI/               Formulários da aplicação
database/           Script de criação e massa de teste MySQL
docs/               Modelagem, decisões e guia de instalação
```

## Funcionalidades

- Login com senha armazenada como hash PBKDF2; primeiro acesso cria a conta administrativa inicial.
- CRUD de clientes, categorias, fornecedores e produtos; gerenciamento de usuários restrito ao perfil ADMIN. Os demais perfis podem apenas consultar e pesquisar usuários. Usuários com vendas, pedidos ou movimentações vinculadas são desativados ao excluir, preservando o histórico.
- Pesquisa nos cadastros, seleção de categoria e filtro de estoque baixo.
- Entradas/saídas manuais de estoque e histórico de movimentações.
- Venda com cliente opcional, subtotal calculado, redução automática de estoque e baixa registrada no histórico.
- Relatório de vendas com descrição dos produtos ou kits vendidos e respectivas quantidades.
- Promoções por período associadas a produtos, aplicadas automaticamente na venda e registradas no desconto.
- Cadastro de combos/kits com composição por produtos e validação dos componentes no estoque.
- Auditoria de vendas e movimentações de estoque, consultável por período.
- Gravação atômica da venda, seus itens e movimentações de estoque em uma transação MySQL.
- Dashboard com indicadores, gráfico de vendas mensais e lista de produtos com estoque baixo.
- Menu lateral com tema visual personalizado e opção para sair e voltar ao login.
- Consulta de vendas por período, totalização e exportação dos relatórios para Excel (.xlsx) e PDF.
- Script SQL com tabelas de cadastros, vendas, promoções, kits, estoque e auditoria, incluindo chaves, índices, restrições, relacionamentos e dados demonstrativos.

## Integrantes

Washington Charles Sousa - RA: 924108056

## Requisitos

- Windows 10/11
- .NET SDK 8.0
- MySQL Server 8.0 ou superior
- MySQL Workbench (opcional, para executar o script visualmente)

## Instalação do banco de dados

1. Instale e inicie o MySQL Server.
2. Abra `database/papelaria_db.sql` no MySQL Workbench e execute o script completo. Ele cria o schema `papelaria_db` e insere categorias, produtos, estoque, clientes, fornecedores, fornecedores de produtos e uma promoção de demonstração.
3. Ou, com o cliente `mysql` no `PATH`, execute no PowerShell:

   ```powershell
   Get-Content .\database\papelaria_db.sql | mysql -u root -p
   ```

O script usa `CREATE TABLE IF NOT EXISTS` e inserções demonstrativas repetíveis. Para restaurar os dados de exemplo do zero, faça backup e remova o schema pela ferramenta administrativa do MySQL antes de executar novamente.

## Configuração e execução

1. Abra `PapelariaApp/PapelariaApp.csproj` no Visual Studio 2022 ou abra a pasta no VS Code.
2. Configure a conexão MySQL. O aplicativo usa `localhost:3306`, banco `papelaria_db`, usuário `root` sem senha por padrão. Neste computador, o serviço MySQL detectado está na porta `3308` e requer a senha root configurada localmente. Defina `PAPELARIA_CONNECTION_STRING` antes de abrir o aplicativo:

   ```powershell
   $env:PAPELARIA_CONNECTION_STRING = "Server=localhost;Port=3308;Database=papelaria_db;User ID=root;Password=SUA_SENHA;"
   ```

   Troque a porta para `3306` se essa for a configuração do seu MySQL. Evite guardar senhas reais no repositório. A variável vale para a sessão atual do PowerShell.
3. Execute:

   ```powershell
   dotnet run --project .\PapelariaApp\PapelariaApp.csproj
   ```

4. No primeiro início, se a tabela de usuários estiver vazia, o sistema cria `admin` com senha temporária `Admin@123`. Cadastre um usuário com senha própria e desative/remova a credencial inicial após a configuração.

## Modelagem do banco

- [Documento de modelagem e decisões](docs/Modelagem.md)
- [Diagrama MER em Mermaid](docs/mer-papelaria.mmd)
- Script de implementação: [database/papelaria_db.sql](database/papelaria_db.sql)
- Modelo exportado: [docs/Modelagem.pdf](docs/Modelagem.pdf)

Há três relacionamentos N:N resolvidos por tabelas associativas: venda–produto (`itens_venda`), fornecedor–produto (`fornecedor_produto`) e promoção–produto (`promocao_produto`). O modelo inclui ainda pedido de compra–produto por `itens_pedido_compra`.

## Capturas de tela

### 1. Login

![Login](docs/screenshots/1-Login.jpg)

### 2. Dashboard e menu

![Dashboard e menu](docs/screenshots/2-Dashboard_Menu.jpg)

### 3. Cadastro de clientes

![Cadastro de clientes](docs/screenshots/3-Clientes.jpg)

### 4. Cadastro de categorias

![Cadastro de categorias](docs/screenshots/4-Categorias.jpg)

### 5. Cadastro de fornecedores

![Cadastro de fornecedores](docs/screenshots/5-Fornecedores.jpg)

### 6. Cadastro de produtos

![Cadastro de produtos](docs/screenshots/6-Produtos.jpg)

### 7. Cadastro de usuários

![Cadastro de usuários](docs/screenshots/7-Usuarios.jpg)

### 8. Cadastro de promoções

![Cadastro de promoções](docs/screenshots/8-Promocoes.jpg)

### 9. Cadastro de combos e kits

![Cadastro de combos e kits](docs/screenshots/9-Combos_Kits.jpg)

### 10. Controle de estoque

![Controle de estoque](docs/screenshots/10-Estoque.jpg)

### 11. Registro de nova venda

![Registro de nova venda](docs/screenshots/11-Nova_venda.jpg)

### 12. Vendas e relatórios

![Vendas e relatórios](docs/screenshots/12-Vendas_relatorios.jpg)

### 13. Auditoria de operações

![Auditoria de operações](docs/screenshots/13-Auditoria.jpg)

## GitHub

Para publicar, crie um repositório público no GitHub, revise os dados dos integrantes e as capturas, e então envie esta pasta como a raiz do projeto. Não inclua senhas ou strings de conexão com credenciais.

## Observações

- Os campos da interface são validados antes de salvar; as operações do banco usam parâmetros.
- O login inicial é criado pela aplicação após a importação do script, portanto a tabela `usuarios` começa vazia no banco novo.
- As tabelas de pedidos de compra e promoções estão modeladas e populadas; a interface operacional desta versão cobre principalmente cadastros, estoque e vendas.
