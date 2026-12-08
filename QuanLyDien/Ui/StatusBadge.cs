using System.Drawing.Drawing2D;

namespace QuanLyDien.Ui;

internal static class StatusBadge
{
    internal static void Paint(Graphics graphics, Rectangle bounds, string text, Font font, bool centered)
    {
        if (bounds.Width < 12 || string.IsNullOrWhiteSpace(text)) return;
        var (background, foreground) = text switch
        {
            "Đã xác nhận" or "Đã thanh toán" or "Đã duyệt" or "Đang áp dụng" or "Đang hoạt động" or "Đã phân công" or "Đã thu đủ"
                => (Color.FromArgb(220, 249, 232), Color.FromArgb(18, 97, 61)),
            "Chờ xác nhận" or "Chờ duyệt" or "Chưa thanh toán" or "Chờ hiệu lực" or "Chưa phân công" or "Còn phải thu" or "Chờ điều chỉnh"
                => (Color.FromArgb(255, 242, 211), Color.FromArgb(122, 72, 7)),
            "Trả lại" or "Từ chối" or "Đã từ chối"
                => (Color.FromArgb(255, 228, 230), Color.FromArgb(146, 38, 53)),
            "Thanh toán một phần"
                => (Color.FromArgb(204, 222, 255), Color.FromArgb(29, 65, 150)),
            _ => (Color.FromArgb(233, 238, 246), Color.FromArgb(63, 79, 103))
        };

        const TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        Size measured = TextRenderer.MeasureText(graphics, text, font, Size.Empty, measureFlags);
        int height = Math.Min(bounds.Height - 2, font.Height + 8);
        if (height < 8) return;
        int width = Math.Min(bounds.Width - 2, measured.Width + 22);
        int x = centered ? bounds.Left + (bounds.Width - width) / 2 : bounds.Left;
        var pill = new Rectangle(x, bounds.Top + (bounds.Height - height) / 2, width, height);
        int diameter = Math.Min(width, height);
        using var path = new GraphicsPath();
        path.AddArc(pill.Left, pill.Top, diameter, height, 90, 180);
        path.AddArc(pill.Right - diameter, pill.Top, diameter, height, 270, 180);
        path.CloseFigure();
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(background);
        graphics.FillPath(brush, path);
        graphics.SmoothingMode = smoothing;
        pill.Inflate(-5, 0);
        TextRenderer.DrawText(graphics, text, font, pill, foreground, measureFlags |
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

