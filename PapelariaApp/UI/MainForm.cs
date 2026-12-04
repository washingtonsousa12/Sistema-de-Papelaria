using PapelariaApp.Data;
using PapelariaApp.Models;

namespace PapelariaApp.UI;

public interface IRefreshable
{
    void RefreshData();
}

public sealed class MainForm : Form
{
    private sealed record NavigationItem(string Title, Control Content, Button Button);

    private readonly User _user;
    private readonly List<NavigationItem> _pages = [];
    private readonly Panel _contentHost = new() { Dock = DockStyle.Fill, Padding = new Padding(22) };
    private readonly Label _pageTitle = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 18, FontStyle.Bold),
        ForeColor = UiStyles.Ink,
        Dock = DockStyle.Left,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public bool LoggedOut { get; private set; }

    public MainForm(User user)
    {
        _user = user;
        Text = "Papelaria | Gestão";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 700);
        Size = new Size(1360, 840);
        BackColor = UiStyles.Canvas;
        Font = new Font("Segoe UI", 9);
        BuildLayout();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = UiStyles.Ink, Padding = new Padding(10, 0, 10, 12) };
        var sidebarLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = UiStyles.Ink
        };
        sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var brand = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = UiStyles.Ink,
            Padding = new Padding(8, 4, 8, 4)
        };
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        brand.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        brand.Controls.Add(new Label
        {
            Text = "PAPELARIA",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            Margin = Padding.Empty
        }, 0, 0);
        brand.Controls.Add(new Label
        {
            Text = "Gestão comercial",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(176, 192, 210),
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Margin = Padding.Empty
        }, 0, 1);

        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = UiStyles.Ink
        };
        sidebarLayout.Controls.Add(brand, 0, 0);
        sidebarLayout.Controls.Add(navigation, 0, 1);
        sidebar.Controls.Add(sidebarLayout);

        AddPage(navigation, "Visão geral", new DashboardForm());
        foreach (var definition in CatalogDefinitions.All)
            AddPage(navigation, definition.Title, new CatalogForm(definition, _user));
        AddPage(navigation, "Estoque", new StockForm(_user));
        AddPage(navigation, "Nova venda", new SaleForm(_user));
        AddPage(navigation, "Vendas e relatórios", new HistoryForm());
        AddPage(navigation, "Auditoria", new AuditForm());

        var mainArea = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        mainArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        mainArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(22, 12, 20, 12)
        };
        var account = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 2, 0, 0)
        };
        var signedIn = new Label
        {
            Text = $"{_user.Name}  ·  {_user.Role}",
            AutoSize = true,
            ForeColor = UiStyles.Muted,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(8, 10, 12, 0)
        };
        var logout = UiStyles.Button("X SAIR");
        logout.AutoSize = false;
        logout.Size = new Size(108, 40);
        logout.BackColor = Color.FromArgb(190, 46, 54);
        logout.ForeColor = Color.White;
        logout.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        logout.TextAlign = ContentAlignment.MiddleCenter;
        logout.Padding = Padding.Empty;
        logout.FlatAppearance.BorderSize = 0;
        logout.FlatAppearance.BorderColor = logout.BackColor;
        logout.FlatAppearance.MouseOverBackColor = Color.FromArgb(168, 35, 42);
        logout.FlatAppearance.MouseDownBackColor = Color.FromArgb(142, 28, 35);
        logout.Margin = new Padding(8, 4, 0, 0);
        logout.Click += (_, _) =>
        {
            LoggedOut = true;
            Close();
        };
        account.Controls.Add(signedIn);
        account.Controls.Add(logout);
        header.Controls.Add(account);
        header.Controls.Add(_pageTitle);

        mainArea.Controls.Add(header, 0, 0);
        mainArea.Controls.Add(_contentHost, 0, 1);
        root.Controls.Add(sidebar, 0, 0);
        root.Controls.Add(mainArea, 1, 0);
        Controls.Add(root);

        SelectPage(_pages[0]);
    }

    private void AddPage(FlowLayoutPanel navigation, string title, Control content)
    {
        var button = new Button
        {
            Text = $"   {title}",
            Width = 204,
            Height = 44,
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            BackColor = UiStyles.Ink,
            ForeColor = Color.FromArgb(222, 230, 239),
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Margin = new Padding(0, 3, 0, 3),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        var page = new NavigationItem(title, content, button);
        button.Click += (_, _) => SelectPage(page);
        navigation.Controls.Add(button);
        _pages.Add(page);
    }

    private void SelectPage(NavigationItem selected)
    {
        _pageTitle.Text = selected.Title;
        foreach (var page in _pages)
        {
            var isSelected = page == selected;
            page.Button.BackColor = isSelected ? UiStyles.Accent : UiStyles.Ink;
            page.Button.ForeColor = isSelected ? Color.White : Color.FromArgb(222, 230, 239);
        }

        _contentHost.Controls.Clear();
        selected.Content.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(selected.Content);
        if (selected.Content is IRefreshable refreshable)
            refreshable.RefreshData();
    }
}

public sealed class DashboardForm : UserControl, IRefreshable
{
    private readonly DashboardDao _dao = new();
    private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Fill, WrapContents = false };
    private readonly DataGridView _grid = UiStyles.Grid();
    private readonly SalesChartControl _chart = new() { Dock = DockStyle.Fill };

    public DashboardForm()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var intro = new Panel { Dock = DockStyle.Fill };
        intro.Controls.Add(new Label
        {
            Text = "Acompanhe os resultados e a operação da sua papelaria.",
            AutoSize = true,
            ForeColor = UiStyles.Muted,
            Location = new Point(6, 24)
        });
        var cardPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 0, 5) };
        cardPanel.Controls.Add(_cards);

        var lower = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 8, 0, 0) };
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        var chartGroup = CreatePanel("Vendas por mês", _chart);
        chartGroup.Padding = new Padding(12);
        var stockPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        stockPanel.Controls.Add(_grid);
        var stockGroup = CreatePanel("Produtos com estoque baixo", stockPanel);
        stockGroup.Margin = new Padding(10, 0, 0, 0);

        lower.Controls.Add(chartGroup, 0, 0);
        lower.Controls.Add(stockGroup, 1, 0);
        layout.Controls.Add(intro, 0, 0);
        layout.Controls.Add(cardPanel, 0, 1);
        layout.Controls.Add(lower, 0, 2);
        Controls.Add(layout);
    }

    public void RefreshData()
    {
        try
        {
            var summary = _dao.ReadSummary();
            _cards.Controls.Clear();
            AddCard("Produtos ativos", summary.Products.ToString(), Color.FromArgb(38, 111, 178));
            AddCard("Clientes", summary.Customers.ToString(), Color.FromArgb(24, 142, 131));
            AddCard("Vendas de hoje", summary.TodaySales.ToString("C"), Color.FromArgb(213, 144, 43));
            AddCard("Estoque baixo", summary.LowStock.ToString(), Color.FromArgb(194, 91, 82));
            _grid.DataSource = _dao.ReadLowStock();
            _chart.Months = _dao.ReadMonthlySales();
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Erro ao carregar o painel: {exception.Message}", "Banco de dados",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddCard(string title, string value, Color accent)
    {
        var card = new Panel
        {
            Width = 190,
            Height = 98,
            BackColor = Color.White,
            Margin = new Padding(2, 5, 6, 5),
            Padding = new Padding(14)
        };
        card.Controls.Add(new Panel { BackColor = accent, Width = 4, Dock = DockStyle.Left });
        card.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true,
            ForeColor = UiStyles.Muted,
            Location = new Point(17, 15)
        });
        card.Controls.Add(new Label
        {
            Text = value,
            AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = accent,
            Location = new Point(17, 41)
        });
        _cards.Controls.Add(card);
    }

    private static GroupBox CreatePanel(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            ForeColor = UiStyles.Ink,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Padding = new Padding(10)
        };
        content.Dock = DockStyle.Fill;
        group.Controls.Add(content);
        return group;
    }
}
