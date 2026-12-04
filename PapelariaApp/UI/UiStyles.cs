namespace PapelariaApp.UI;

public static class UiStyles
{
    public static readonly Color Ink = Color.FromArgb(26, 38, 56);
    public static readonly Color Muted = Color.FromArgb(103, 113, 128);
    public static readonly Color Accent = Color.FromArgb(24, 142, 131);
    public static readonly Color Canvas = Color.FromArgb(244, 247, 250);
    public static readonly Color Border = Color.FromArgb(220, 225, 232);

    public static Button Button(string text, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Color.White,
            ForeColor = primary ? Color.White : Ink,
            Padding = new Padding(12, 7, 12, 7),
            Margin = new Padding(4),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        return button;
    }

    public static DataGridView Grid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersDefaultCellStyle = { BackColor = Color.FromArgb(237, 241, 246), ForeColor = Ink, Font = new Font("Segoe UI", 9, FontStyle.Bold) },
            DefaultCellStyle = { SelectionBackColor = Color.FromArgb(218, 234, 249), SelectionForeColor = Ink, Padding = new Padding(4) },
            RowTemplate = { Height = 32 }
        };
    }

    public static Label Heading(string text, int size = 18) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Segoe UI", size, FontStyle.Bold),
        ForeColor = Ink,
        Margin = new Padding(4, 8, 4, 12)
    };

    public static TextBox TextInput(bool password = false) => new()
    {
        Width = 250,
        Height = 32,
        Font = new Font("Segoe UI", 10),
        UseSystemPasswordChar = password,
        Margin = new Padding(4, 2, 4, 12)
    };
}
