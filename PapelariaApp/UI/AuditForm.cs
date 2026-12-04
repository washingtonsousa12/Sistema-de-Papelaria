using PapelariaApp.Data;

namespace PapelariaApp.UI;

public sealed class AuditForm : UserControl, IRefreshable
{
    private readonly AuditDao _dao = new();
    private readonly DataGridView _grid = UiStyles.Grid();
    private readonly DateTimePicker _from = new() { Width = 140, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _through = new() { Width = 140, Format = DateTimePickerFormat.Short };

    public AuditForm()
    {
        _from.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _through.Value = DateTime.Today;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = new Panel { Dock = DockStyle.Fill };
        var headingLabel = UiStyles.Heading("Auditoria de operações");
        headingLabel.Dock = DockStyle.Fill;
        headingLabel.TextAlign = ContentAlignment.MiddleLeft;
        headingLabel.Margin = new Padding(4, 0, 4, 0);
        heading.Controls.Add(headingLabel);
        root.Controls.Add(heading, 0, 0);
        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        top.Controls.Add(AddInput("De", _from));
        top.Controls.Add(AddInput("Até", _through));
        var filter = UiStyles.Button("Consultar", primary: true);
        filter.Click += (_, _) => RefreshData();
        top.Controls.Add(filter);
        root.Controls.Add(top, 0, 1);
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6), BackColor = Color.White };
        panel.Controls.Add(_grid);
        root.Controls.Add(panel, 0, 2);
        Controls.Add(root);
    }

    public void RefreshData()
    {
        try
        {
            _grid.DataSource = _dao.Read(_from.Value.Date, _through.Value.Date);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao consultar auditoria: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Control AddInput(string label, Control input)
    {
        var group = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(4) };
        group.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = UiStyles.Muted });
        group.Controls.Add(input);
        return group;
    }
}
