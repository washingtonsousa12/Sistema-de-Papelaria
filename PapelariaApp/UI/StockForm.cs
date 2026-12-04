using PapelariaApp.Data;
using PapelariaApp.Models;

namespace PapelariaApp.UI;

public sealed class StockForm : UserControl, IRefreshable
{
    private readonly User _user;
    private readonly StockDao _dao = new();
    private readonly CatalogDao _catalogDao = new();
    private readonly DataGridView _inventoryGrid = UiStyles.Grid();
    private readonly DataGridView _movementGrid = UiStyles.Grid();
    private readonly ComboBox _product = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _category = new() { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox _lowOnly = new() { Text = "Somente estoque baixo", AutoSize = true, Padding = new Padding(6) };

    public StockForm(User user)
    {
        _user = user;
        BuildLayout();
        LoadOptions();
        RefreshData();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(UiStyles.Heading("Controle de estoque"), 0, 0);
        var tabs = new TabControl { Dock = DockStyle.Fill };

        var inventoryPage = new TabPage("Saldo atual") { BackColor = Color.White, Padding = new Padding(10) };
        var inventoryLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        inventoryLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, FlowDirection = FlowDirection.LeftToRight };
        filters.Controls.Add(new Label { Text = "Categoria", AutoSize = true, Padding = new Padding(4, 8, 2, 0) });
        filters.Controls.Add(_category);
        filters.Controls.Add(_lowOnly);
        var filterButton = UiStyles.Button("Aplicar filtros");
        filterButton.Click += (_, _) => LoadInventory();
        filters.Controls.Add(filterButton);
        var movementButton = UiStyles.Button("Registrar movimentação", primary: true);
        movementButton.Click += (_, _) => RegisterMovement();
        filters.Controls.Add(movementButton);
        inventoryLayout.Controls.Add(filters, 0, 0);
        inventoryLayout.Controls.Add(_inventoryGrid, 0, 1);
        inventoryPage.Controls.Add(inventoryLayout);

        var movementsPage = new TabPage("Histórico de movimentações") { BackColor = Color.White, Padding = new Padding(10) };
        var movementLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        movementLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        movementLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var refresh = UiStyles.Button("Atualizar histórico");
        refresh.Click += (_, _) => LoadMovements();
        movementLayout.Controls.Add(refresh, 0, 0);
        movementLayout.Controls.Add(_movementGrid, 0, 1);
        movementsPage.Controls.Add(movementLayout);

        tabs.TabPages.Add(inventoryPage);
        tabs.TabPages.Add(movementsPage);
        tabs.SelectedIndexChanged += (_, _) =>
        {
            if (tabs.SelectedIndex == 1)
                LoadMovements();
        };
        root.Controls.Add(tabs, 0, 1);
        Controls.Add(root);
    }

    private void LoadOptions()
    {
        try
        {
            _product.DisplayMember = "descricao";
            _product.ValueMember = "id";
            _product.DataSource = _dao.ReadProductOptions();
            var categories = _catalogDao.ReadLookup("SELECT id, nome FROM categorias ORDER BY nome")
                .Rows.Cast<System.Data.DataRow>()
                .Select(row => Convert.ToString(row["nome"])!)
                .Prepend("Todas")
                .ToArray();
            _category.DataSource = categories;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao carregar opções de estoque: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void RefreshData() => LoadInventory();

    private void LoadInventory()
    {
        try
        {
            var category = _category.SelectedIndex <= 0 ? null : _category.Text;
            _inventoryGrid.DataSource = _dao.ReadInventory(category, _lowOnly.Checked);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao consultar estoque: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadMovements()
    {
        try
        {
            _movementGrid.DataSource = _dao.ReadMovements();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao consultar movimentações: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RegisterMovement()
    {
        using var dialog = new Form
        {
            Text = "Registrar movimentação",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(420, 330),
            BackColor = Color.White,
            Font = Font
        };
        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
            Padding = new Padding(18)
        };
        layout.Controls.Add(UiStyles.Heading("Entrada ou saída de estoque", 16));
        var productCopy = _product.Clone();
        AddInput(layout, "Produto", productCopy);
        var typeCopy = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
        typeCopy.Items.AddRange(["ENTRADA", "SAIDA"]);
        typeCopy.SelectedIndex = 0;
        AddInput(layout, "Tipo", typeCopy);
        var quantityCopy = new NumericUpDown { Minimum = 1, Maximum = 1_000_000, Width = 260 };
        AddInput(layout, "Quantidade", quantityCopy);
        var reason = UiStyles.TextInput();
        AddInput(layout, "Motivo", reason);
        var save = UiStyles.Button("Registrar", primary: true);
        save.Click += (_, _) =>
        {
            if (productCopy.SelectedValue is null or DBNull || string.IsNullOrWhiteSpace(reason.Text))
            {
                MessageBox.Show("Selecione um produto e informe o motivo.", "Validação", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                _dao.RegisterMovement(Convert.ToInt32(productCopy.SelectedValue), _user.Id, typeCopy.Text,
                    (int)quantityCopy.Value, reason.Text);
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
            catch (Exception exception)
            {
                MessageBox.Show($"Não foi possível registrar a movimentação: {exception.Message}", "Estoque",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        layout.Controls.Add(save);
        dialog.Controls.Add(layout);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            LoadOptions();
            LoadInventory();
            LoadMovements();
        }
    }

    private static void AddInput(Control parent, string label, Control input)
    {
        parent.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = UiStyles.Muted, Margin = new Padding(4, 4, 4, 2) });
        parent.Controls.Add(input);
    }
}

internal static class ControlExtensions
{
    public static ComboBox Clone(this ComboBox source)
    {
        var copy = new ComboBox { Width = 360, DropDownStyle = ComboBoxStyle.DropDownList };
        copy.DisplayMember = source.DisplayMember;
        copy.ValueMember = source.ValueMember;
        copy.DataSource = source.DataSource;
        return copy;
    }
}
