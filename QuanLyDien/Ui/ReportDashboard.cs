using System.Drawing.Drawing2D;
using System.Globalization;
using QuanLyDien.Data.Repositories;

namespace QuanLyDien.Ui;

/// <summary>
/// Bảng điều khiển trực quan cho màn Báo cáo: thẻ số liệu của kỳ đang chọn, biểu đồ cột chồng
/// phải thu/đã thu theo kỳ, biểu đồ đường sản lượng theo kỳ và tỉ lệ thu theo tuyến của kỳ đang chọn.
/// Tự vẽ bằng GDI+ nên không cần thêm thư viện; mọi kích thước tính theo chiều cao font để đúng ở mọi mức DPI.
/// </summary>
internal sealed class ReportDashboard : Control
{
    // Bảng màu đã kiểm tra tương phản và mù màu (xanh = đã thu, cam = còn phải thu).
    private static readonly Color Collected = ColorTranslator.FromHtml("#257de0");
    private static readonly Color Outstanding = ColorTranslator.FromHtml("#f47230");
    private static readonly Color Grid = Color.FromArgb(228, 234, 243);
    private static readonly Color Track = Color.FromArgb(236, 241, 248);

    private sealed record Hit(RectangleF Bounds, string Tip, DateTime? Month);

    private readonly List<Hit> hits = [];
    private readonly ToolTip tip = new() { InitialDelay = 150, ReshowDelay = 50, AutoPopDelay = 8000 };
    private Hit? hovered;
    private List<PeriodReport> periods = [];
    private List<RouteReport> routes = [];
    private DateTime? selected;
    private bool showAll;

    internal event Action<DateTime>? PeriodClicked;

    public ReportDashboard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Theme.Canvas;
        ForeColor = Theme.Navy;
        AccessibleName = "Biểu đồ báo cáo cuối kỳ";
        AccessibleRole = AccessibleRole.Chart;
    }

    internal void SetData(IEnumerable<PeriodReport> periodData, IEnumerable<RouteReport> routeData)
    {
        periods = periodData.OrderBy(p => p.Month).ToList();
        routes = routeData.ToList();
        if (selected is null || periods.All(p => p.Month != selected))
            selected = periods.LastOrDefault()?.Month;
        Invalidate();
    }

    internal void Select(DateTime? month)
    {
        if (month is null || (month == selected && !showAll)) return;
        selected = month;
        showAll = false;
        Invalidate();
    }

    /// <summary>Kỳ đang xem, hoặc tổng hợp mọi kỳ khi người dùng bỏ chọn (bấm lại cột đang chọn).</summary>
    private PeriodReport Current()
    {
        if (!showAll) return periods.FirstOrDefault(p => p.Month == selected) ?? periods[^1];
        return new PeriodReport(DateTime.MinValue, periods[0].Start, periods[^1].End,
            periods.Sum(p => p.Recorded), periods.Sum(p => p.Meters), periods.Sum(p => p.Invoices),
            periods.Sum(p => p.Usage), periods.Sum(p => p.Total), periods.Sum(p => p.Paid));
    }

    private static string ClickHint(bool active) => active ? "Bấm lần nữa để xem tất cả kỳ" : "Bấm để xem kỳ này";

    private string Scope(PeriodReport p) => showAll ? "tất cả kỳ" : $"kỳ {p.Month:MM/yyyy}";

    protected override void Dispose(bool disposing)
    {
        if (disposing) tip.Dispose();
        base.Dispose(disposing);
    }

    // ===================== Vẽ =====================

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        hits.Clear();
        int u = Font.Height;
        var area = new Rectangle(0, 0, Width, Height);
        if (periods.Count == 0)
        {
            TextRenderer.DrawText(g, "Chưa có kỳ ghi điện để lập báo cáo.", Font, area, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var current = Current();
        int gap = u * 2 / 3;
        int tileHeight = (int)(u * 4.2);
        DrawTiles(g, new Rectangle(0, 0, Width, tileHeight), current, gap);

        var charts = new Rectangle(0, tileHeight + gap, Width, Height - tileHeight - gap);
        if (charts.Height < u * 6) return;
        bool narrow = charts.Width < u * 60;
        int w1 = (int)(charts.Width * (narrow ? .37 : .38)), w2 = (int)(charts.Width * (narrow ? .30 : .27));
        int w3 = charts.Width - w1 - w2 - gap * 2;
        DrawAmountChart(g, new Rectangle(charts.X, charts.Y, w1, charts.Height));
        DrawUsageChart(g, new Rectangle(charts.X + w1 + gap, charts.Y, w2, charts.Height));
        DrawRouteChart(g, new Rectangle(charts.X + w1 + w2 + gap * 2, charts.Y, w3, charts.Height), current);
    }

    private void DrawTiles(Graphics g, Rectangle area, PeriodReport p, int gap)
    {
        decimal balance = p.Total - p.Paid;
        string rate = p.Total == 0 ? "—" : $"{p.Paid / p.Total:P0}";
        var tiles = new (string Label, string Value, string Note, Color? Mark)[]
        {
            ($"Phải thu · {Scope(p)}",Money(p.Total), $"{p.Invoices:N0} hóa đơn", null),
            ("Đã thu", Money(p.Paid), $"{rate} số phải thu", Collected),
            ("Còn phải thu", Money(balance), balance == 0 ? "Đã thu đủ" : $"{Share(balance, p.Total)} chưa thu", Outstanding),
            ("Tiến độ ghi chỉ số", $"{p.Recorded:N0}/{p.Meters:N0}", $"{p.Usage:#,0.###} kWh đã lập hóa đơn", null),
        };
        int width = (area.Width - gap * (tiles.Length - 1)) / tiles.Length;
        using var labelFont = new Font(Font.FontFamily, Font.Size * .9f);
        using var valueFont = new Font(Font.FontFamily, Font.Size * 1.55f, FontStyle.Bold);
        int u = Font.Height;
        for (int i = 0; i < tiles.Length; i++)
        {
            var r = new Rectangle(area.X + i * (width + gap), area.Y, width, area.Height);
            Card(g, r);
            var (label, value, note, mark) = tiles[i];
            int x = r.X + u * 3 / 4;
            if (mark is Color color)
            {
                using var brush = new SolidBrush(color);
                g.FillEllipse(brush, x, r.Y + u * 0.55f, u * .55f, u * .55f);
                x += (int)(u * .85);
            }
            DrawText(g, label, labelFont, new Rectangle(x, r.Y + u / 3, r.Right - x - u / 2, u), Theme.Muted);
            var full = value;
            if (TextRenderer.MeasureText(g, value, valueFont).Width > r.Width - u && i < 3)
                value = (i == 0 ? Short(p.Total) : i == 1 ? Short(p.Paid) : Short(balance)) + " đ";
            DrawText(g, value, valueFont, new Rectangle(r.X + u * 3 / 4, r.Y + u * 5 / 4, r.Width - u, valueFont.Height), Theme.Navy);
            DrawText(g, note, labelFont, new Rectangle(r.X + u * 3 / 4, r.Bottom - u * 13 / 10, r.Width - u, u), Theme.Muted);
            hits.Add(new(r, $"{label}: {full}\n{note}", null));
        }
    }

    private void DrawAmountChart(Graphics g, Rectangle card)
    {
        const string title = "Phải thu theo kỳ (đ)";
        var plot = ChartFrame(g, card, title);
        int u = Font.Height;
        using var titleFont = new Font(Font, FontStyle.Bold);
        int titleEnd = card.X + u * 3 / 4 + TextRenderer.MeasureText(g, title, titleFont).Width + u;
        // Chú giải ở góc phải tiêu đề.
        var legend = new[] { ("Đã thu", Collected), ("Còn phải thu", Outstanding) };
        int lx = card.Right - u / 2, ly = card.Y + u / 2;
        using (var small = new Font(Font.FontFamily, Font.Size * .85f))
        {
            int legendWidth = legend.Sum(l => TextRenderer.MeasureText(g, l.Item1, small).Width + (int)(u * .75) + u / 2);
            if (card.Right - u / 2 - legendWidth < titleEnd)
            {
                // Không đủ chỗ cạnh tiêu đề: đưa chú giải xuống dòng dưới và hạ vùng vẽ.
                ly += (int)(u * 1.4);
                plot = Rectangle.FromLTRB(plot.X, plot.Y + u, plot.Right, plot.Bottom);
            }
            foreach (var (name, color) in legend.Reverse())
            {
                int tw = TextRenderer.MeasureText(g, name, small).Width;
                lx -= tw;
                DrawText(g, name, small, new Rectangle(lx, ly, tw, u), Theme.Muted);
                lx -= (int)(u * .75);
                using var brush = new SolidBrush(color);
                FillRounded(g, brush, new RectangleF(lx, ly + u * .28f, u * .55f, u * .55f), 2);
                lx -= u / 2;
            }
        }

        decimal max = Nice(periods.Max(p => p.Total));
        DrawYAxis(g, plot, max, v => Short(v));
        float slot = plot.Width / (float)periods.Count;
        float bar = Math.Min(slot * .5f, u * 2.6f);
        string monthFormat = MonthFormat(g, slot);
        foreach (var (p, i) in periods.Select((p, i) => (p, i)))
        {
            float cx = plot.X + slot * (i + .5f);
            bool active = !showAll && p.Month == selected;
            float hPaid = max == 0 ? 0 : (float)(p.Paid / max) * plot.Height;
            float hDue = max == 0 ? 0 : (float)((p.Total - p.Paid) / max) * plot.Height;
            int alpha = active || showAll ? 255 : 120;
            using var paidBrush = new SolidBrush(Color.FromArgb(alpha, Collected));
            using var dueBrush = new SolidBrush(Color.FromArgb(alpha, Outstanding));
            var paidRect = new RectangleF(cx - bar / 2, plot.Bottom - hPaid, bar, hPaid);
            var dueRect = new RectangleF(cx - bar / 2, paidRect.Y - hDue - (hDue > 0 && hPaid > 0 ? 2 : 0), bar, hDue);
            if (hDue > 0) FillRounded(g, dueBrush, dueRect, 4, topOnly: true);
            if (hPaid > 0) FillRounded(g, paidBrush, paidRect, 4, topOnly: hDue <= 0);

            var top = hDue > 0 ? dueRect.Y : paidRect.Y;
            using var bold = new Font(Font, active ? FontStyle.Bold : FontStyle.Regular);
            DrawText(g, Short(p.Total), bold, Rect(cx - slot / 2 - u, top - u * 1.2f, slot + u * 2, u), Theme.Navy, center: true);
            DrawText(g, p.Month.ToString(monthFormat), bold, Rect(cx - slot / 2 - u, plot.Bottom + u / 4f, slot + u * 2, u),
                active ? Theme.Navy : Theme.Muted, center: true);

            var tipText = $"Kỳ {p.Month:MM/yyyy}\nPhải thu: {p.Total:N0} đ\nĐã thu: {p.Paid:N0} đ ({Share(p.Paid, p.Total)})\n" +
                $"Còn phải thu: {p.Total - p.Paid:N0} đ\n{ClickHint(active)}";
            hits.Add(new(Rect(cx - slot / 2, plot.Y, slot, plot.Height + u * 1.4f), tipText, p.Month));
        }
    }

    private void DrawUsageChart(Graphics g, Rectangle card)
    {
        var plot = ChartFrame(g, card, "Sản lượng theo kỳ (kWh)");
        int u = Font.Height;
        decimal max = Nice(periods.Max(p => p.Usage));
        DrawYAxis(g, plot, max, v => v >= 1000 ? $"{v / 1000:0.#}k" : $"{v:0}");
        float slot = plot.Width / (float)periods.Count;
        var points = periods.Select((p, i) => new PointF(plot.X + slot * (i + .5f),
            plot.Bottom - (max == 0 ? 0 : (float)(p.Usage / max) * plot.Height))).ToArray();
        string monthFormat = MonthFormat(g, slot);
        bool compact = periods.Any(p => TextRenderer.MeasureText(g, $"{p.Usage:#,0}", Font).Width > slot + u / 2);
        if (points.Length > 1)
        {
            using var pen = new Pen(Collected, 2) { LineJoin = LineJoin.Round };
            g.DrawLines(pen, points);
        }
        for (int i = 0; i < points.Length; i++)
        {
            var p = periods[i];
            bool active = !showAll && p.Month == selected;
            float d = active ? u * .65f : u * .5f;
            using var ring = new SolidBrush(Color.White);
            using var dot = new SolidBrush(Collected);
            g.FillEllipse(ring, points[i].X - d / 2 - 2, points[i].Y - d / 2 - 2, d + 4, d + 4);
            g.FillEllipse(dot, points[i].X - d / 2, points[i].Y - d / 2, d, d);
            using var font = new Font(Font, active ? FontStyle.Bold : FontStyle.Regular);
            DrawText(g, compact ? Short(p.Usage) : $"{p.Usage:#,0}", font,
                Rect(points[i].X - slot / 2 - u, points[i].Y - u * 1.5f, slot + u * 2, u), Theme.Navy, center: true);
            DrawText(g, p.Month.ToString(monthFormat), font, Rect(points[i].X - slot / 2 - u, plot.Bottom + u / 4f, slot + u * 2, u),
                active ? Theme.Navy : Theme.Muted, center: true);
            hits.Add(new(Rect(points[i].X - slot / 2, plot.Y, slot, plot.Height + u * 1.4f),
                $"Kỳ {p.Month:MM/yyyy}\nSản lượng: {p.Usage:#,0.###} kWh\nHóa đơn: {p.Invoices:N0}\n{ClickHint(active)}", p.Month));
        }
    }

    private void DrawRouteChart(Graphics g, Rectangle card, PeriodReport current)
    {
        var plot = ChartFrame(g, card, $"Tỉ lệ thu theo tuyến · {Scope(current)}", axisLabels: false);
        int u = Font.Height;
        var rows = (showAll
            ? routes.GroupBy(r => r.Route).Select(x => new RouteReport(DateTime.MinValue, x.Key, x.Sum(r => r.Recorded),
                x.Sum(r => r.Meters), x.Sum(r => r.Invoices), x.Sum(r => r.Usage), x.Sum(r => r.Total), x.Sum(r => r.Paid)))
            : routes.Where(r => r.Month == current.Month)).OrderBy(r => r.Route).ToList();
        if (rows.Count == 0)
        {
            DrawText(g, "Chưa có dữ liệu tuyến cho kỳ này.", Font, plot, Theme.Muted, center: true);
            return;
        }
        float rowHeight = Math.Min(plot.Height / (float)rows.Count, u * 2.4f);
        using var small = new Font(Font.FontFamily, Font.Size * .9f);
        int nameWidth = Math.Min(plot.Width / 3, (int)rows.Max(r => TextRenderer.MeasureText(g, Code(r.Route), small).Width) + u / 2);
        int valueWidth = TextRenderer.MeasureText(g, "100% · còn 99,9 tr", small).Width;
        bool brief = plot.Width - nameWidth - valueWidth - u / 2 < u * 4;
        if (brief) valueWidth = TextRenderer.MeasureText(g, "100%", small).Width;
        float trackX = plot.X + nameWidth, trackW = plot.Width - nameWidth - valueWidth - u / 2;
        if (trackW < u) return;
        float barH = Math.Min(rowHeight * .45f, u * .8f);
        using var trackBrush = new SolidBrush(Track);
        using var fill = new SolidBrush(Collected);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            float y = plot.Y + i * rowHeight;
            float cy = y + rowHeight / 2;
            decimal ratio = r.Total == 0 ? 0 : r.Paid / r.Total;
            DrawText(g, Code(r.Route), small, Rect(plot.X, cy - u / 2f, nameWidth, u), Theme.Navy);
            FillRounded(g, trackBrush, new RectangleF(trackX, cy - barH / 2, trackW, barH), 4);
            if (ratio > 0)
                FillRounded(g, fill, new RectangleF(trackX, cy - barH / 2, Math.Max(barH, trackW * (float)ratio), barH), 4);
            string label = r.Total == 0 ? "—" : brief ? $"{ratio:P0}" : $"{ratio:P0} · còn {Short(r.Total - r.Paid)}";
            DrawText(g, label, small, Rect(trackX + trackW + u / 3f, cy - u / 2f, valueWidth + u / 2f, u), Theme.Muted);
            hits.Add(new(Rect(plot.X, y, plot.Width, rowHeight),
                $"{r.Route}\nGhi chỉ số: {r.Recorded}/{r.Meters} công tơ\nPhải thu: {r.Total:N0} đ\n" +
                $"Đã thu: {r.Paid:N0} đ ({Share(r.Paid, r.Total)})\nCòn phải thu: {r.Total - r.Paid:N0} đ", null));
        }
    }

    // ===================== Khung, trục, tiện ích vẽ =====================

    private Rectangle ChartFrame(Graphics g, Rectangle card, string title, bool axisLabels = true)
    {
        Card(g, card);
        int u = Font.Height;
        using var titleFont = new Font(Font, FontStyle.Bold);
        DrawText(g, title, titleFont, new Rectangle(card.X + u * 3 / 4, card.Y + u / 2, card.Width - u * 3 / 2, u + 2), Theme.Navy);
        int left = axisLabels ? (int)(u * 3.2) : u * 3 / 4;
        int bottom = axisLabels ? (int)(u * 1.6) : u * 3 / 4;
        return Rectangle.FromLTRB(card.X + left, card.Y + u * 3, card.Right - u * 3 / 4, card.Bottom - bottom);
    }

    private void DrawYAxis(Graphics g, Rectangle plot, decimal max, Func<decimal, string> format)
    {
        int u = Font.Height;
        using var pen = new Pen(Grid, 1);
        using var small = new Font(Font.FontFamily, Font.Size * .85f);
        const int ticks = 4;
        for (int i = 0; i <= ticks; i++)
        {
            float y = plot.Bottom - plot.Height * i / (float)ticks;
            g.DrawLine(pen, plot.X, y, plot.Right, y);
            DrawText(g, format(max * i / ticks), small, Rect(plot.X - u * 3.1f, y - u / 2f, u * 2.8f, u), Theme.Muted, right: true);
        }
    }

    private void Card(Graphics g, Rectangle r)
    {
        using var path = RoundedPath(new RectangleF(r.X, r.Y, r.Width - 1, r.Height - 1), 8, false);
        using var brush = new SolidBrush(Color.White);
        using var pen = new Pen(Theme.Border);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }

    private static void FillRounded(Graphics g, Brush brush, RectangleF r, float radius, bool topOnly = false)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var path = RoundedPath(r, Math.Min(radius, Math.Min(r.Width, r.Height) / 2), topOnly);
        g.FillPath(brush, path);
    }

    private static GraphicsPath RoundedPath(RectangleF r, float radius, bool topOnly)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        if (d <= 0) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        if (topOnly)
        {
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
        }
        else
        {
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        }
        path.CloseFigure();
        return path;
    }

    private static void DrawText(Graphics g, string text, Font font, Rectangle r, Color color, bool center = false, bool right = false)
    {
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        if (center) flags |= TextFormatFlags.HorizontalCenter;
        if (right) flags |= TextFormatFlags.Right;
        TextRenderer.DrawText(g, text, font, r, color, flags);
    }

    private string MonthFormat(Graphics g, float slot)
    {
        using var bold = new Font(Font, FontStyle.Bold);
        return TextRenderer.MeasureText(g, "00/0000", bold).Width <= slot + Font.Height / 2 ? "MM/yyyy" : "MM/yy";
    }

    private static Rectangle Rect(float x, float y, float w, float h) => Rectangle.Round(new RectangleF(x, y, w, h));

    private static string Code(string route) => route.Split(" · ")[0];

    private static string Money(decimal value) => $"{value:N0} đ";

    private static string Share(decimal part, decimal total) => total == 0 ? "—" : $"{part / total:P0}";

    /// <summary>Viết gọn số tiền: 49,4 tr · 1,2 tỷ.</summary>
    private static string Short(decimal value)
    {
        var c = CultureInfo.CurrentCulture;
        return Math.Abs(value) switch
        {
            >= 1_000_000_000m => (value / 1_000_000_000m).ToString("0.#", c) + " tỷ",
            >= 1_000_000m => (value / 1_000_000m).ToString("0.#", c) + " tr",
            >= 1_000m => (value / 1_000m).ToString("0.#", c) + "k",
            _ => value.ToString("0", c)
        };
    }

    /// <summary>Làm tròn lên mốc đẹp (1, 2, 2.5, 5 × 10^n) để trục chia 4 khoảng dễ đọc.</summary>
    private static decimal Nice(decimal max)
    {
        if (max <= 0) return 1;
        double raw = (double)max / 4;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double step = new[] { 1, 2, 2.5, 5, 10 }.Select(f => f * magnitude).First(s => s >= raw);
        return (decimal)(step * 4);
    }

    // ===================== Tương tác =====================

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = hits.LastOrDefault(h => h.Bounds.Contains(e.Location));
        Cursor = hit?.Month is not null ? Cursors.Hand : Cursors.Default;
        if (ReferenceEquals(hit, hovered)) return;
        hovered = hit;
        if (hit is null) tip.Hide(this);
        else tip.Show(hit.Tip, this, e.X + 14, e.Y + 18);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = null;
        tip.Hide(this);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (hits.LastOrDefault(h => h.Bounds.Contains(e.Location))?.Month is not DateTime month) return;
        if (!showAll && month == selected)
        {
            // Bấm lại kỳ đang chọn: bỏ chọn, mọi cột sáng như nhau và số liệu là tổng các kỳ.
            showAll = true;
            hovered = null;
            Invalidate();
            return;
        }
        Select(month);
        PeriodClicked?.Invoke(month);
    }
}
