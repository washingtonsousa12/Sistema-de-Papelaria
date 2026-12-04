using System.Data;
using PapelariaApp.Data;

namespace PapelariaApp.UI;

public sealed class HistoryForm : UserControl, IRefreshable
{
    private readonly SalesDao _dao = new();
    private readonly DataGridView _grid = UiStyles.Grid();
    private readonly DateTimePicker _from = new() { Width = 140, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _through = new() { Width = 140, Format = DateTimePickerFormat.Short };
    private readonly Label _summary = new() { AutoSize = true, ForeColor = UiStyles.Ink, Padding = new Padding(6, 8, 6, 0) };
    private DataTable _reportTable = new();
    private DateTime? _loadedFrom;
    private DateTime? _loadedThrough;

    public HistoryForm()
    {
        _from.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _through.Value = DateTime.Today;
        BuildLayout();
        RefreshData();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = new Panel { Dock = DockStyle.Fill };
        heading.Controls.Add(UiStyles.Heading("Vendas e relatórios"));

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(4, 0, 4, 2)
        };
        AddInput(top, "De", _from);
        AddInput(top, "Até", _through);
        var filter = UiStyles.Button("Consultar", primary: true);
        filter.Margin = new Padding(4, 18, 8, 0);
        filter.Click += (_, _) => LoadReport();
        top.Controls.Add(filter);
        var excel = UiStyles.Button("Exportar Excel");
        excel.Margin = new Padding(4, 18, 4, 0);
        excel.Click += (_, _) => ExportReport(excel: true);
        top.Controls.Add(excel);
        var pdf = UiStyles.Button("Exportar PDF");
        pdf.Margin = new Padding(4, 18, 10, 0);
        pdf.Click += (_, _) => ExportReport(excel: false);
        top.Controls.Add(pdf);
        _summary.Margin = new Padding(8, 23, 4, 0);
        top.Controls.Add(_summary);

        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(6) };
        panel.Controls.Add(_grid);
        root.Controls.Add(heading, 0, 0);
        root.Controls.Add(top, 0, 1);
        root.Controls.Add(panel, 0, 2);
        Controls.Add(root);
    }

    public void RefreshData() => LoadReport();

    private bool LoadReport()
    {
        try
        {
            if (_from.Value.Date > _through.Value.Date)
                throw new InvalidOperationException("A data inicial não pode ser posterior à data final.");
            var from = _from.Value.Date;
            var through = _through.Value.Date;
            var table = _dao.ReadHistory(from, through);
            _reportTable = table;
            _loadedFrom = from;
            _loadedThrough = through;
            _grid.DataSource = table;
            if (_grid.Columns.Contains("Total"))
                _grid.Columns["Total"].DefaultCellStyle.Format = "C";
            decimal total = 0;
            foreach (DataRow row in table.Rows)
                total += Convert.ToDecimal(row["Total"]);
            _summary.Text = $"{table.Rows.Count} venda(s)  |  Total no período: {total:C}";
            return true;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao gerar relatório: {exception.Message}", "Vendas",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void ExportReport(bool excel)
    {
        var extension = excel ? "xlsx" : "pdf";
        using var dialog = new SaveFileDialog
        {
            AddExtension = true,
            DefaultExt = extension,
            FileName = $"vendas_{_from.Value:yyyyMMdd}_{_through.Value:yyyyMMdd}.{extension}",
            Filter = excel ? "Arquivo do Excel (*.xlsx)|*.xlsx" : "Documento PDF (*.pdf)|*.pdf",
            Title = excel ? "Exportar relatório para Excel" : "Exportar relatório para PDF"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            if (_loadedFrom != _from.Value.Date || _loadedThrough != _through.Value.Date)
            {
                if (!LoadReport())
                    return;
            }

            if (excel)
                ReportExporter.ExportExcel(_reportTable, dialog.FileName);
            else
                ReportExporter.ExportPdf(_reportTable, dialog.FileName, _from.Value.Date, _through.Value.Date);
            MessageBox.Show($"Relatório exportado com sucesso:\n{dialog.FileName}", "Exportação",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Não foi possível exportar o relatório.\n\n{exception.Message}", "Exportação",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void AddInput(Control parent, string label, Control input)
    {
        var group = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(4, 8, 4, 2) };
        group.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = UiStyles.Muted });
        group.Controls.Add(input);
        parent.Controls.Add(group);
    }
}
