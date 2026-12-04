using System.ComponentModel;
using System.Data;
using PapelariaApp.Data;
using PapelariaApp.Models;

namespace PapelariaApp.UI;

public sealed class SaleForm : UserControl, IRefreshable
{
    private sealed record CustomerOption(int? Id, string Name);

    private readonly User _user;
    private readonly SalesDao _dao = new();
    private readonly ComboBox _products = new() { Width = 420, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _kits = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _customers = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _quantity = new() { Width = 110, Minimum = 1, Maximum = 100_000, Value = 1 };
    private readonly BindingList<SaleLine> _lines = [];
    private readonly DataGridView _grid = UiStyles.Grid();
    private readonly Label _totalLabel = new() { AutoSize = true, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = UiStyles.Accent };

    public SaleForm(User user)
    {
        _user = user;
        BuildLayout();
        RefreshData();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(UiStyles.Heading("Registrar venda"), 0, 0);

        var inputs = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = Color.White, Padding = new Padding(12) };
        AddInput(inputs, "Cliente (opcional)", _customers);
        AddInput(inputs, "Produto", _products);
        AddInput(inputs, "Quantidade", _quantity);
        var add = UiStyles.Button("Adicionar item", primary: true);
        add.Click += (_, _) => AddLine();
        inputs.Controls.Add(add);
        AddInput(inputs, "Combo / Kit", _kits);
        var addKit = UiStyles.Button("Adicionar kit");
        addKit.Click += (_, _) => AddKit();
        inputs.Controls.Add(addKit);
        root.Controls.Add(inputs, 0, 1);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4, 12, 4, 4) };
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        _grid.AutoGenerateColumns = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = nameof(SaleLine.ProductId),
            DataPropertyName = nameof(SaleLine.ProductId),
            Visible = false
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = nameof(SaleLine.ProductName),
            DataPropertyName = nameof(SaleLine.ProductName),
            HeaderText = "Produto",
            FillWeight = 2
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = nameof(SaleLine.Quantity),
            DataPropertyName = nameof(SaleLine.Quantity),
            HeaderText = "Quantidade"
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = nameof(SaleLine.UnitPrice),
            DataPropertyName = nameof(SaleLine.UnitPrice),
            HeaderText = "Preço unitário",
            DefaultCellStyle = { Format = "C" }
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = nameof(SaleLine.Total),
            DataPropertyName = nameof(SaleLine.Total),
            HeaderText = "Total",
            DefaultCellStyle = { Format = "C" }
        });
        _grid.DataSource = _lines;
        bottom.Controls.Add(_grid, 0, 0);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var finish = UiStyles.Button("Finalizar venda", primary: true);
        finish.Click += (_, _) => CompleteSale();
        var remove = UiStyles.Button("Remover item");
        remove.Click += (_, _) => RemoveLine();
        _totalLabel.Text = "Total: R$ 0,00";
        footer.Controls.Add(finish);
        footer.Controls.Add(remove);
        footer.Controls.Add(_totalLabel);
        bottom.Controls.Add(footer, 0, 1);
        root.Controls.Add(bottom, 0, 2);
        Controls.Add(root);
    }

    public void RefreshData()
    {
        try
        {
            _products.DisplayMember = "descricao";
            _products.ValueMember = "id";
            _products.DataSource = _dao.ReadProductOptions();
            _kits.DisplayMember = "descricao";
            _kits.ValueMember = "id";
            _kits.DataSource = _dao.ReadKitOptions();

            var customers = _dao.ReadCustomerOptions().Rows.Cast<DataRow>()
                .Select(row => new CustomerOption(Convert.ToInt32(row["id"]), Convert.ToString(row["nome"])!))
                .Prepend(new CustomerOption(null, "Consumidor não identificado"))
                .ToList();
            _customers.DisplayMember = nameof(CustomerOption.Name);
            _customers.ValueMember = nameof(CustomerOption.Id);
            _customers.DataSource = customers;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao carregar produtos/clientes: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddLine()
    {
        if (_products.SelectedItem is not DataRowView selected)
        {
            MessageBox.Show("Cadastre pelo menos um produto ativo antes de registrar uma venda.", "Validação",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var productId = Convert.ToInt32(selected["id"]);
        var stock = Convert.ToInt32(selected["quantidade"]);
        var existing = _lines.FirstOrDefault(line => line.ProductId == productId);
        var requested = (existing?.Quantity ?? 0) + (int)_quantity.Value;
        if (requested > stock)
        {
            MessageBox.Show($"Estoque insuficiente. Disponível: {stock}.", "Estoque", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (existing is not null)
        {
            var index = _lines.IndexOf(existing);
            _lines[index] = existing with { Quantity = requested };
        }
        else
        {
            _lines.Add(new SaleLine(productId, Convert.ToString(selected["descricao"])!,
                (int)_quantity.Value, Convert.ToDecimal(selected["preco_venda"])));
        }
        UpdateTotal();
    }

    private void AddKit()
    {
        if (_kits.SelectedItem is not DataRowView selected)
        {
            MessageBox.Show("Cadastre pelo menos um kit ativo antes de vender.", "Validação",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var kitId = Convert.ToInt32(selected["id"]);
        var stock = Convert.ToInt32(selected["quantidade"]);
        var quantity = (int)_quantity.Value;
        if (quantity > stock)
        {
            MessageBox.Show($"Estoque insuficiente para os componentes deste kit. Disponível: {stock}.",
                "Estoque", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var existing = _lines.FirstOrDefault(line => line.KitId == kitId);
        if (existing is not null)
        {
            var index = _lines.IndexOf(existing);
            _lines[index] = existing with { Quantity = existing.Quantity + quantity };
        }
        else
        {
            _lines.Add(new SaleLine(0, Convert.ToString(selected["descricao"])!,
                quantity, Convert.ToDecimal(selected["preco_venda"]), kitId));
        }
        UpdateTotal();
    }

    private void RemoveLine()
    {
        if (_grid.CurrentRow?.DataBoundItem is SaleLine line)
            _lines.Remove(line);
        UpdateTotal();
    }

    private void CompleteSale()
    {
        if (_lines.Count == 0)
        {
            MessageBox.Show("Adicione produtos à venda.", "Validação", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            var customerId = _customers.SelectedValue is null or DBNull
                ? (int?)null
                : Convert.ToInt32(_customers.SelectedValue);
            var saleId = _dao.CreateSaleWithPromotions(_user.Id, customerId, _lines.ToArray());
            _lines.Clear();
            UpdateTotal();
            RefreshData();
            MessageBox.Show($"Venda #{saleId} registrada com sucesso.", "Venda concluída",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Não foi possível finalizar a venda. Nenhuma alteração foi aplicada.\n\n{exception.Message}",
                "Erro na venda", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdateTotal()
    {
        _totalLabel.Text = $"Total: {_lines.Sum(line => line.Total):C}";
    }

    private static void AddInput(Control parent, string label, Control input)
    {
        var group = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(6) };
        group.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = UiStyles.Muted });
        group.Controls.Add(input);
        parent.Controls.Add(group);
    }
}
