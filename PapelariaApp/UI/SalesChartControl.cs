using System.Drawing.Drawing2D;
using PapelariaApp.UI;

namespace PapelariaApp.UI;

public sealed class SalesChartControl : Control
{
    private IReadOnlyList<(DateTime Month, decimal Total)> _months = [];

    public SalesChartControl()
    {
        BackColor = Color.White;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    public IReadOnlyList<(DateTime Month, decimal Total)> Months
    {
        get => _months;
        set
        {
            _months = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(BackColor);

        var bounds = ClientRectangle;
        var left = 54f;
        var right = Math.Max(left + 1, bounds.Width - 14f);
        var top = 18f;
        var bottom = Math.Max(top + 1, bounds.Height - 34f);
        if (bounds.Width < 100 || bounds.Height < 100)
            return;

        if (_months.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, "Sem dados de vendas para exibir.",
                Font, bounds, UiStyles.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var max = _months.Max(item => item.Total);
        if (max <= 0)
            max = 1;
        using var gridPen = new Pen(UiStyles.Border, 1);
        using var textBrush = new SolidBrush(UiStyles.Muted);
        using var barBrush = new SolidBrush(UiStyles.Accent);
        using var highlightBrush = new SolidBrush(Color.FromArgb(24, 142, 131));
        using var valueFont = new Font("Segoe UI", 8);

        for (var i = 0; i <= 4; i++)
        {
            var y = top + (bottom - top) * i / 4;
            e.Graphics.DrawLine(gridPen, left, y, right, y);
            var amount = max * (4 - i) / 4;
            var label = amount.ToString("N0");
            var size = TextRenderer.MeasureText(label, valueFont);
            TextRenderer.DrawText(e.Graphics, label, valueFont, new Point(2, (int)y - size.Height / 2), UiStyles.Muted);
        }

        var step = (right - left) / _months.Count;
        var barWidth = Math.Min(38f, step * 0.58f);
        for (var i = 0; i < _months.Count; i++)
        {
            var item = _months[i];
            var height = (float)((double)(item.Total / max) * (bottom - top));
            var x = left + step * i + (step - barWidth) / 2;
            var y = bottom - height;
            var bar = new RectangleF(x, y, barWidth, height);
            using (var path = RoundedRectangle(bar, 5))
                e.Graphics.FillPath(i == _months.Count - 1 ? highlightBrush : barBrush, path);

            var monthLabel = item.Month.ToString("MMM");
            var monthSize = TextRenderer.MeasureText(monthLabel, valueFont);
            TextRenderer.DrawText(e.Graphics, monthLabel, valueFont,
                new Point((int)(x + barWidth / 2 - monthSize.Width / 2), (int)bottom + 7), UiStyles.Muted);

            if (item.Total > 0)
            {
                var totalLabel = item.Total.ToString("N0");
                var totalSize = TextRenderer.MeasureText(totalLabel, valueFont);
                TextRenderer.DrawText(e.Graphics, totalLabel, valueFont,
                    new Point((int)(x + barWidth / 2 - totalSize.Width / 2), Math.Max((int)top, (int)y - totalSize.Height - 2)),
                    UiStyles.Ink);
            }
        }
    }

    private static GraphicsPath RoundedRectangle(RectangleF rectangle, float radius)
    {
        var path = new GraphicsPath();
        if (rectangle.Height < radius * 2 || rectangle.Width < radius * 2)
        {
            path.AddRectangle(rectangle);
            return path;
        }

        var diameter = radius * 2;
        path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
