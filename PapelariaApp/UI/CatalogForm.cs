using System.Globalization;
using System.Data;
using PapelariaApp.Data;
using PapelariaApp.Models;

namespace PapelariaApp.UI;

public sealed class CatalogForm : UserControl, IRefreshable
{
    private readonly CatalogDefinition _definition;
    private readonly bool _canManageUsers;
    private readonly CatalogDao _dao = new();
    private readonly DataGridView _grid = UiStyles.Grid();
    private readonly Dictionary<string, Control> _editors = [];
    private readonly TextBox _search = UiStyles.TextInput();
    private int? _selectedId;

    public CatalogForm(CatalogDefinition definition, User user)
    {
        _definition = definition;
        _canManageUsers = definition.Table != "usuarios" ||
            string.Equals(user.Role, "ADMIN", StringComparison.OrdinalIgnoreCase);
        BuildLayout();
        RefreshData();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = UiStyles.Heading(_definition.Title);
        var searchPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _search.Width = 260;
        _search.PlaceholderText = "Pesquisar...";
        var searchButton = UiStyles.Button("Pesquisar");
        searchButton.Click += (_, _) => RefreshData(_search.Text);
        var allButton = UiStyles.Button("Todos");
        allButton.Click += (_, _) => { _search.Clear(); RefreshData(); };
        searchPanel.Controls.Add(_search);
        searchPanel.Controls.Add(searchButton);
        searchPanel.Controls.Add(allButton);
        if (_definition.Table == "usuarios" && !_canManageUsers)
            searchPanel.Controls.Add(new Label
            {
                Text = "Somente administradores podem gerenciar usuários.",
                AutoSize = true,
                ForeColor = UiStyles.Muted,
                Padding = new Padding(8, 10, 4, 0)
            });
        root.Controls.Add(title, 0, 0);
        root.Controls.Add(searchPanel, 1, 0);

        var gridPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(6) };
        gridPanel.Controls.Add(_grid);
        _grid.SelectionChanged += (_, _) => LoadSelected();
        root.Controls.Add(gridPanel, 0, 1);
        if (!_canManageUsers)
            root.SetColumnSpan(gridPanel, 2);

        if (!_canManageUsers)
        {
            Controls.Add(root);
            return;
        }

        var editor = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(14)
        };
        editor.Controls.Add(UiStyles.Heading("Dados", 15));
        foreach (var field in _definition.Fields)
        {
            editor.Controls.Add(new Label { Text = field.Label, AutoSize = true, ForeColor = UiStyles.Muted, Margin = new Padding(4, 5, 4, 1) });
            Control input = CreateEditor(field);
            input.Margin = new Padding(4, 0, 4, 6);
            _editors[field.Name] = input;
            editor.Controls.Add(input);
        }

        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
        var save = UiStyles.Button("Salvar", primary: true);
        save.Click += (_, _) => Save();
        var clear = UiStyles.Button("Novo / Limpar");
        clear.Click += (_, _) => ClearEditors();
        var delete = UiStyles.Button("Excluir");
        delete.Click += (_, _) => Delete();
        buttons.Controls.Add(save);
        buttons.Controls.Add(clear);
        buttons.Controls.Add(delete);
        editor.Controls.Add(buttons);
        root.Controls.Add(editor, 1, 1);
        Controls.Add(root);
    }

    private Control CreateEditor(CatalogField field)
    {
        switch (field.Kind)
        {
            case FieldKind.Boolean:
                return new CheckBox { Text = "Sim", AutoSize = true, Checked = true };
            case FieldKind.Choice:
                var combo = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
                if (field.LookupSql is not null)
                {
                    combo.DisplayMember = "nome";
                    combo.ValueMember = "id";
                    combo.DataSource = _dao.ReadLookup(field.LookupSql);
                }
                else
                {
                    combo.Items.AddRange(field.Choices ?? []);
                    if (combo.Items.Count > 0)
                        combo.SelectedIndex = 0;
                }
                return combo;
            case FieldKind.Password:
                return UiStyles.TextInput(password: true);
            default:
                return UiStyles.TextInput();
        }
    }

    public void RefreshData() => RefreshData(null);

    private void RefreshData(string? search)
    {
        try
        {
            _grid.DataSource = _dao.Read(_definition, search);
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                if (!_definition.Columns.Contains(column.Name))
                    column.Visible = false;
                column.HeaderText = column.Name switch
                {
                    "id" => "ID", "sku" => "SKU", "nome" => "Nome", "documento" => "Documento",
                    "email" => "E-mail", "telefone" => "Telefone", "endereco" => "Endereço",
                    "descricao" => "Descrição", "categoria" => "Categoria", "preco_venda" => "Preço de venda",
                    "custo" => "Custo", "estoque_minimo" => "Estoque mínimo", "ativo" => "Ativo",
                    "categoria_id" => "Categoria (ID)", "nome_completo" => "Nome completo",
                    "usuario" => "Usuário", "perfil" => "Perfil", _ => column.Name
                };
            }
            if (_grid.Columns.Contains("categoria_id"))
                _grid.Columns["categoria_id"].Visible = false;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao carregar {_definition.Title.ToLowerInvariant()}: {exception.Message}",
                "Banco de dados", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadSelected()
    {
        if (_grid.CurrentRow is not { Selected: true, DataBoundItem: DataRowView row })
            return;
        _selectedId = Convert.ToInt32(row["id"]);
        foreach (var field in _definition.Fields)
        {
            if (!_editors.TryGetValue(field.Name, out var editor))
                continue;
            if (field.Kind == FieldKind.Password)
            {
                editor.Text = string.Empty;
                continue;
            }

            var value = row.Row.Table.Columns.Contains(field.Name) ? row[field.Name] : DBNull.Value;
            if (editor is CheckBox checkBox)
                checkBox.Checked = value != DBNull.Value && Convert.ToBoolean(value);
            else if (editor is ComboBox combo)
            {
                if (combo.DataSource is not null)
                    combo.SelectedValue = value;
                else
                    combo.SelectedItem = Convert.ToString(value);
            }
            else
                editor.Text = value == DBNull.Value ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
        }
    }

    private void Save()
    {
        if (!_canManageUsers)
        {
            MessageBox.Show("Somente administradores podem gerenciar usuários.", "Acesso negado",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var values = new Dictionary<string, object?>();
            foreach (var field in _definition.Fields)
            {
                var editor = _editors[field.Name];
                object? value = editor switch
                {
                    CheckBox checkBox => checkBox.Checked,
                    ComboBox combo when combo.DataSource is not null => combo.SelectedValue,
                    ComboBox combo => combo.SelectedItem,
                    _ => editor.Text.Trim()
                };

                if (field.Kind == FieldKind.Password && string.IsNullOrWhiteSpace(Convert.ToString(value)))
                {
                    values[field.Name] = null;
                    continue;
                }
                if (field.Required && (value is null || string.IsNullOrWhiteSpace(Convert.ToString(value))))
                    throw new InvalidOperationException($"O campo '{field.Label}' é obrigatório.");
                if (field.Kind == FieldKind.Decimal)
                {
                    if (!decimal.TryParse(Convert.ToString(value), NumberStyles.Number,
                            CultureInfo.CurrentCulture, out var decimalValue))
                        throw new InvalidOperationException($"Informe um valor numérico válido para '{field.Label}'.");
                    value = decimalValue;
                }
                if (field.Kind == FieldKind.Integer)
                {
                    if (!int.TryParse(Convert.ToString(value), out var integerValue))
                        throw new InvalidOperationException($"Informe um número inteiro válido para '{field.Label}'.");
                    value = integerValue;
                }
                if (field.Kind == FieldKind.Password && value is not null)
                    value = PasswordHasher.Hash(Convert.ToString(value)!);
                values[field.Name] = value;
            }

            _dao.Save(_definition, _selectedId, values);
            ClearEditors();
            RefreshData(_search.Text);
            MessageBox.Show("Registro salvo com sucesso.", "Concluído", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Não foi possível salvar o registro: {exception.Message}", "Validação / banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Delete()
    {
        if (!_canManageUsers)
        {
            MessageBox.Show("Somente administradores podem gerenciar usuários.", "Acesso negado",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!_selectedId.HasValue)
        {
            MessageBox.Show("Selecione um registro para excluir.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show("Deseja realmente excluir o registro selecionado?", "Confirmar exclusão",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            var deactivated = _dao.Delete(_definition, _selectedId.Value);
            ClearEditors();
            RefreshData(_search.Text);
            if (deactivated)
                MessageBox.Show(
                    "Este usuário possui vendas, pedidos ou movimentações vinculadas. Para preservar o histórico, a conta foi desativada em vez de removida.",
                    "Usuário desativado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Não foi possível excluir o registro. Verifique se ele já está associado a outros dados.\n\n{exception.Message}",
                "Banco de dados", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearEditors()
    {
        _selectedId = null;
        foreach (var editor in _editors.Values)
        {
            if (editor is CheckBox checkBox)
                checkBox.Checked = true;
            else if (editor is ComboBox combo && combo.Items.Count > 0)
                combo.SelectedIndex = 0;
            else if (editor is TextBox textBox)
                textBox.Clear();
        }
        _grid.ClearSelection();
    }
}
