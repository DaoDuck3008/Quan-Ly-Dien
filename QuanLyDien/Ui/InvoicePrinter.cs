using System.Drawing.Printing;
using System.Globalization;
using QuanLyDien.Data.Repositories;

namespace QuanLyDien.Ui;

/// <summary>
/// Bản in hóa đơn theo mẫu hóa đơn GTGT trong tài liệu (trang 1) kèm bảng kê điện năng tiêu thụ (trang 2).
/// Đơn vị vẽ là 1/100 inch, trùng với đơn vị mặc định của PrintDocument.
/// </summary>
internal static class InvoicePrinter
{
    private static readonly Color Red = Color.FromArgb(192, 0, 0);
    private static readonly Color Green = Color.FromArgb(0, 128, 0);
    private static readonly Color Ink = Color.FromArgb(20, 20, 20);
    private static readonly Color Line = Color.FromArgb(90, 90, 90);
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private const string Font = "Times New Roman";

    private const string None = "Không có";

    internal static string Number(BillingInvoice invoice) => invoice.Id.ToString("00000000");
    internal static string Serial(BillingInvoice invoice, SellerInfo seller) => $"1K{invoice.IssuedAt:yy}T{seller.SerialSuffix}";

    internal static void Preview(IWin32Window owner, BillingInvoice invoice, InvoicePrintInfo info, SellerInfo seller)
    {
        using var document = CreateDocument(invoice, info, seller);
        // Hiện cả hai trang cạnh nhau: trang 1 là hóa đơn, trang 2 là bảng kê điện năng tiêu thụ.
        using var dialog = new PrintPreviewDialog { Document = document, Width = 1400, Height = 950, UseAntiAlias = true };
        dialog.PrintPreviewControl.Columns = 2;
        dialog.PrintPreviewControl.AutoZoom = true;
        dialog.Text = $"Xem trước hóa đơn {invoice.Code} (2 trang: hóa đơn và bảng kê)";
        dialog.ShowDialog(owner);
    }

    internal static PrintDocument CreateDocument(BillingInvoice invoice, InvoicePrintInfo info, SellerInfo seller)
    {
        var document = new PrintDocument { DocumentName = $"Hoa don {invoice.Code}" };
        var a4 = document.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p => p.Kind == PaperKind.A4);
        if (a4 is not null) document.DefaultPageSettings.PaperSize = a4;
        document.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);
        int page = 0;
        document.BeginPrint += (_, _) => page = 0;
        document.PrintPage += (_, e) =>
        {
            Draw(e.Graphics!, e.MarginBounds, page, invoice, info, seller);
            e.HasMorePages = ++page < 2;
        };
        return document;
    }

    internal static void Draw(Graphics g, Rectangle area, int page, BillingInvoice invoice, InvoicePrintInfo info, SellerInfo seller)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        if (page == 0) DrawInvoice(g, area, invoice, info, seller);
        else DrawStatement(g, area, invoice, info, seller);
    }

    private static void DrawInvoice(Graphics g, Rectangle area, BillingInvoice invoice, InvoicePrintInfo info, SellerInfo seller)
    {
        using var pen = new Pen(Line, 1f);
        float left = area.Left, right = area.Right, width = area.Width, y = area.Top;
        float pad = 10;

        // Bên bán
        y += 6;
        Text(g, seller.Name.ToUpper(Vi), left + pad, y, 13f, FontStyle.Bold, Red);
        y += 22;
        y = Field(g, "Mã số thuế", "Tax Code", seller.TaxCode, left + pad, y, width - 2 * pad);
        y = Field(g, "Địa chỉ", "Address", seller.Address, left + pad, y, width - 2 * pad);
        y = Field(g, "Điện thoại", "Phone Number", seller.Phone, left + pad, y, width - 2 * pad);
        y = Field(g, "Thông tin thanh toán", "Payment Information",
            $"•  Số TK: {seller.BankAccount}   •  Tại NH: {seller.Bank}", left + pad, y, width - 2 * pad);
        y += 4;
        g.DrawLine(pen, left, y, right, y);

        // Tiêu đề
        float titleTop = y + 8;
        Center(g, "HÓA ĐƠN GIÁ TRỊ GIA TĂNG", left, width, titleTop, 16f, FontStyle.Bold, Red);
        Center(g, "(VAT INVOICE)", left, width, titleTop + 26, 12f, FontStyle.Bold | FontStyle.Italic, Red);
        Center(g, "Bản thể hiện của hóa đơn điện tử", left, width, titleTop + 46, 9.5f, FontStyle.Bold, Ink);
        Center(g, "(Electronic invoice display)", left, width, titleTop + 62, 8.5f, FontStyle.Italic, Ink);
        var issued = invoice.IssuedAt;
        Center(g, $"Ngày (Date) {issued:dd}  tháng (month) {issued:MM}  năm (year) {issued:yyyy}", left, width,
            titleTop + 80, 9.5f, FontStyle.Regular, Ink);
        float serialX = right - 190;
        Field(g, "Ký hiệu", "Serial", Serial(invoice, seller), serialX, titleTop + 6, 185);
        Field(g, "Số", "No", Number(invoice), serialX, titleTop + 26, 185);
        y = titleTop + 104;
        g.DrawLine(pen, left, y, right, y);

        // Bên mua
        y += 6;
        float half = left + pad + (width - 2 * pad) * 0.58f, full = width - 2 * pad, rest = right - pad - half;
        y = Field(g, "Họ tên người mua hàng", "Buyer name", invoice.Customer, left + pad, y, full);
        Field(g, "Số hộ chiếu", "Passport No", info.Passport ?? None, half, y, rest);
        y = Field(g, "Tên đơn vị", "Company name", info.CompanyName ?? $"{None} (khách hàng cá nhân)", left + pad, y, half - left - pad);
        Field(g, "Số định danh", "ID No", info.IdNumber ?? None, half, y, rest);
        y = Field(g, "Mã số thuế", "Tax code", info.TaxCode ?? None, left + pad, y, half - left - pad);
        y = Field(g, "Mã số đơn vị có quan hệ với ngân sách", "State budget related unit code", info.BudgetCode ?? None,
            left + pad, y, full);
        y = Field(g, "Địa chỉ", "Address", info.Address, left + pad, y, full);
        Field(g, "Điện thoại", "Phone", info.Phone ?? None, half, y, rest);
        y = Field(g, "Mã khách hàng", "Customer's Code", info.CustomerCode, left + pad, y, half - left - pad);
        y = Field(g, "Số tài khoản", "Account No",
            info.BankAccount is null ? None : $"{info.BankAccount}  –  {info.Bank}", left + pad, y, full);
        Field(g, "Đồng tiền thanh toán", "Payment currency", "VND", half, y, rest);
        y = Field(g, "Hình thức thanh toán", "Payment method", info.PaymentMethods, left + pad, y, half - left - pad);
        y += 6;

        // Bảng hàng hóa, dịch vụ
        float[] cols = [0.07f, 0.40f, 0.08f, 0.13f, 0.13f, 0.19f];
        float[] xs = new float[cols.Length + 1];
        xs[0] = left + pad;
        for (int i = 0; i < cols.Length; i++) xs[i + 1] = xs[i] + cols[i] * full;
        string[] heads = ["STT", "Tên hàng hóa, dịch vụ", "ĐVT", "Số lượng", "Đơn giá", "Thành tiền"];
        string[] english = ["(No.)", "(Description)", "(Unit)", "(Quantity)", "(Unit price)", "(Amount)"];
        string[] letters = ["A", "B", "C", "1", "2", "3=1x2"];
        float tableTop = y;
        Row(g, pen, xs, y, 40, i => Cell(g, heads[i] + "\n" + english[i], xs[i], y, xs[i + 1] - xs[i], 40, 9f, FontStyle.Bold, StringAlignment.Center));
        y += 40;
        Row(g, pen, xs, y, 20, i => Cell(g, letters[i], xs[i], y, xs[i + 1] - xs[i], 20, 9f, FontStyle.Bold, StringAlignment.Center));
        y += 20;
        var usage = invoice.Lines.Sum(l => l.Usage);
        var description = $"Điện tiêu thụ tháng {invoice.Month:MM} năm {invoice.Month:yyyy} từ ngày {info.PeriodStart:dd/MM/yyyy} "
            + $"đến ngày {info.PeriodEnd:dd/MM/yyyy}\nHợp đồng {invoice.Contract}, công tơ {info.Serial}"
            + $"\n(kèm theo bảng kê số {Number(invoice)} ngày {issued:dd} tháng {issued:MM} năm {issued:yyyy})";
        string[] values = ["1", description, "kWh", usage.ToString("#,0.###", Vi), "-", invoice.Subtotal.ToString("N0", Vi)];
        StringAlignment[] aligns = [StringAlignment.Center, StringAlignment.Near, StringAlignment.Center,
            StringAlignment.Far, StringAlignment.Center, StringAlignment.Far];
        Row(g, pen, xs, y, 90, i => Cell(g, values[i], xs[i], y, xs[i + 1] - xs[i], 90, 9.5f, FontStyle.Regular, aligns[i]));
        y += 90;

        // Tổng tiền
        float boxLeft = xs[0], boxRight = xs[^1], mid = xs[3];
        TotalRow(g, pen, boxLeft, boxRight, y, null, ("Cộng tiền hàng", "Total amount", invoice.Subtotal.ToString("N0", Vi)));
        y += 22;
        TotalRow(g, pen, boxLeft, boxRight, y, mid, ("Thuế suất GTGT", "VAT rate", $"{invoice.TaxRate:0.##}%"),
            ("Tiền thuế GTGT", "VAT amount", invoice.Tax.ToString("N0", Vi)));
        y += 22;
        TotalRow(g, pen, boxLeft, boxRight, y, mid, ("Tỷ giá", "Exchanged rate", "1 VND"),
            ("Tổng cộng tiền thanh toán", "Total payment", invoice.Total.ToString("N0", Vi)));
        y += 22;
        float wordsHeight = 34;
        g.DrawRectangle(pen, boxLeft, y, boxRight - boxLeft, wordsHeight);
        Field(g, "Số tiền bằng chữ", "Amount in words", MoneyInWords(invoice.Total), boxLeft + 6, y + 4, boxRight - boxLeft - 12);
        y += wordsHeight;
        g.DrawLine(pen, boxLeft, tableTop, boxLeft, y);

        // Chữ ký
        y += 26;
        float colW = full / 2;
        Center(g, "Người mua hàng (Buyer)", xs[0], colW, y, 10f, FontStyle.Bold, Green);
        Center(g, "Người bán hàng (Seller)", xs[0] + colW, colW, y, 10f, FontStyle.Bold, Green);
        Center(g, "(Ký, ghi rõ họ tên)", xs[0], colW, y + 18, 8.5f, FontStyle.Italic, Ink);
        Center(g, "(Ký, ghi rõ họ tên)", xs[0] + colW, colW, y + 18, 8.5f, FontStyle.Italic, Ink);
        using (var stampPen = new Pen(Green, 1.2f))
        {
            var stamp = new RectangleF(xs[0] + colW + colW / 2 - 130, y + 44, 260, 50);
            g.DrawRectangle(stampPen, stamp.X, stamp.Y, stamp.Width, stamp.Height);
            Cell(g, $"Ký bởi: {seller.Name.ToUpper(Vi)}\nKý ngày: {issued:dd/MM/yyyy}", stamp.X, stamp.Y, stamp.Width,
                stamp.Height, 8.5f, FontStyle.Regular, StringAlignment.Near);
        }
        Center(g, invoice.Customer, xs[0], colW, y + 74, 10f, FontStyle.Bold, Ink);

        // Khung ngoài và ghi chú
        g.DrawRectangle(pen, left, area.Top, width, area.Bottom - 24 - area.Top);
        Center(g, "Bản in từ phần mềm Quản lý điện (bài tập) – không thay thế hóa đơn điện tử theo quy định.",
            left, width, area.Bottom - 18, 7.5f, FontStyle.Italic, Color.Gray);
    }

    private static void DrawStatement(Graphics g, Rectangle area, BillingInvoice invoice, InvoicePrintInfo info, SellerInfo seller)
    {
        using var pen = new Pen(Line, 1f);
        float left = area.Left, width = area.Width, y = area.Top + 10, pad = 10, full = width - 2 * pad;
        Center(g, "BẢNG KÊ CHI TIẾT ĐIỆN NĂNG TIÊU THỤ", left, width, y, 14f, FontStyle.Bold, Red);
        Center(g, $"(Kèm theo hóa đơn ký hiệu {Serial(invoice, seller)} số {Number(invoice)} ngày {invoice.IssuedAt:dd/MM/yyyy} · mã trong hệ thống {invoice.Code})", left, width, y + 24,
            9.5f, FontStyle.Italic, Ink);
        y += 56;
        var usage = invoice.Lines.Sum(l => l.Usage);
        y = Field(g, "Đơn vị bán điện", null, seller.Name, left + pad, y, full);
        y = Field(g, "Khách hàng", null, $"{invoice.Customer}  ·  Mã KH {info.CustomerCode}", left + pad, y, full);
        y = Field(g, "Địa chỉ sử dụng điện", null, info.Address, left + pad, y, full);
        y = Field(g, "Mã hợp đồng", null, invoice.Contract, left + pad, y, full);
        y = Field(g, "Số công tơ", null, info.Serial, left + pad, y, full);
        y = Field(g, "Kỳ ghi điện", null,
            $"Tháng {invoice.Month:MM/yyyy}  (từ {info.PeriodStart:dd/MM/yyyy} đến {info.PeriodEnd:dd/MM/yyyy})", left + pad, y, full);
        y = Field(g, "Chỉ số đầu kỳ / cuối kỳ", null,
            $"{(invoice.EndReading - usage).ToString("#,0.###", Vi)}  /  {invoice.EndReading.ToString("#,0.###", Vi)}", left + pad, y, full);
        y = Field(g, "Điện năng tiêu thụ", null, $"{usage.ToString("#,0.###", Vi)} kWh", left + pad, y, full);
        y = Field(g, "Biểu giá áp dụng", null, invoice.Tariff, left + pad, y, full);
        y += 10;

        float[] cols = [0.16f, 0.28f, 0.26f, 0.30f];
        float[] xs = new float[cols.Length + 1];
        xs[0] = left + pad;
        for (int i = 0; i < cols.Length; i++) xs[i + 1] = xs[i] + cols[i] * full;
        string[] heads = ["Bậc", "Sản lượng (kWh)", "Đơn giá (đ/kWh)", "Thành tiền (đ)"];
        Row(g, pen, xs, y, 26, i => Cell(g, heads[i], xs[i], y, xs[i + 1] - xs[i], 26, 9.5f, FontStyle.Bold, StringAlignment.Center));
        y += 26;
        foreach (var line in invoice.Lines)
        {
            string[] cells = [$"Bậc {line.Level}", line.Usage.ToString("#,0.###", Vi), line.Rate.ToString("N0", Vi), line.Amount.ToString("N0", Vi)];
            Row(g, pen, xs, y, 24, i => Cell(g, cells[i], xs[i], y, xs[i + 1] - xs[i], 24, 9.5f, FontStyle.Regular,
                i == 0 ? StringAlignment.Center : StringAlignment.Far));
            y += 24;
        }
        (string Label, string Value)[] totals =
        [
            ("Cộng", invoice.Subtotal.ToString("N0", Vi)),
            ($"Thuế GTGT {invoice.TaxRate:0.##}%", invoice.Tax.ToString("N0", Vi)),
            ("Tổng cộng tiền thanh toán", invoice.Total.ToString("N0", Vi))
        ];
        foreach (var (label, value) in totals)
        {
            g.DrawRectangle(pen, xs[0], y, xs[^1] - xs[0], 24);
            g.DrawLine(pen, xs[3], y, xs[3], y + 24);
            Cell(g, label, xs[0], y, xs[3] - xs[0], 24, 9.5f, FontStyle.Bold, StringAlignment.Far);
            Cell(g, value, xs[3], y, xs[4] - xs[3], 24, 9.5f, FontStyle.Bold, StringAlignment.Far);
            y += 24;
        }
        y += 14;
        Field(g, "Số tiền bằng chữ", null, MoneyInWords(invoice.Total), left + pad, y, full);
        Center(g, "Bản in từ phần mềm Quản lý điện (bài tập) – không thay thế hóa đơn điện tử theo quy định.",
            left, width, area.Bottom - 18, 7.5f, FontStyle.Italic, Color.Gray);
    }

    // ---- Vẽ chữ ----

    private static void Text(Graphics g, string text, float x, float y, float size, FontStyle style, Color color)
    {
        using var font = new Font(Font, size, style);
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, x, y);
    }

    private static void Center(Graphics g, string text, float x, float width, float y, float size, FontStyle style, Color color)
    {
        using var font = new Font(Font, size, style);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(text, font, brush, new RectangleF(x, y, width, font.GetHeight(g) * 2), format);
    }

    /// <summary>Nhãn tiếng Việt in đậm, chú thích tiếng Anh in nghiêng, rồi giá trị. Trả về y của dòng kế tiếp.</summary>
    private static float Field(Graphics g, string label, string? english, string? value, float x, float y, float width)
    {
        using var bold = new Font(Font, 9.5f, FontStyle.Bold);
        using var italic = new Font(Font, 9.5f, FontStyle.Italic);
        using var regular = new Font(Font, 9.5f);
        using var brush = new SolidBrush(Ink);
        using var format = StringFormat.GenericTypographic;
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        float cx = x;
        var head = english is null ? label : label + " ";
        g.DrawString(head, bold, brush, cx, y, format);
        cx += g.MeasureString(head, bold, PointF.Empty, format).Width;
        if (english is not null)
        {
            g.DrawString($"({english})", italic, brush, cx, y, format);
            cx += g.MeasureString($"({english})", italic, PointF.Empty, format).Width;
        }
        g.DrawString(":", bold, brush, cx, y, format);
        cx += g.MeasureString(": ", bold, PointF.Empty, format).Width;
        float lineHeight = regular.GetHeight(g) + 3;
        if (string.IsNullOrEmpty(value)) return y + lineHeight;
        var box = new RectangleF(cx, y, Math.Max(20, x + width - cx), lineHeight * 3);
        var size = g.MeasureString(value, regular, box.Size);
        g.DrawString(value, regular, brush, box);
        return y + Math.Max(lineHeight, size.Height + 3);
    }

    private static void Cell(Graphics g, string text, float x, float y, float width, float height, float size,
        FontStyle style, StringAlignment align)
    {
        using var font = new Font(Font, size, style);
        using var brush = new SolidBrush(Ink);
        using var format = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, new RectangleF(x + 4, y + 1, width - 8, height - 2), format);
    }

    private static void Row(Graphics g, Pen pen, float[] xs, float y, float height, Action<int> drawCell)
    {
        g.DrawRectangle(pen, xs[0], y, xs[^1] - xs[0], height);
        for (int i = 1; i < xs.Length - 1; i++) g.DrawLine(pen, xs[i], y, xs[i], y + height);
        for (int i = 0; i < xs.Length - 1; i++) drawCell(i);
    }

    private static void TotalRow(Graphics g, Pen pen, float left, float right, float y, float? split,
        (string Label, string English, string Value) first, (string Label, string English, string Value)? second = null)
    {
        g.DrawRectangle(pen, left, y, right - left, 22);
        if (second is { } s && split is float mid)
        {
            g.DrawLine(pen, mid, y, mid, y + 22);
            Field(g, first.Label, first.English, first.Value, left + 6, y + 4, mid - left - 12);
            TotalValue(g, s, mid + 6, y, right - mid - 12);
        }
        else TotalValue(g, first, left + 6, y, right - left - 12);
    }

    private static void TotalValue(Graphics g, (string Label, string English, string Value) item, float x, float y, float width)
    {
        Field(g, item.Label, item.English, null, x, y + 4, width);
        using var font = new Font(Font, 9.5f, FontStyle.Bold);
        using var brush = new SolidBrush(Ink);
        using var format = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        g.DrawString(item.Value, font, brush, new RectangleF(x, y + 2, width, 22), format);
    }

    // ---- Đọc số tiền bằng chữ ----

    private static readonly string[] Digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];
    private static readonly string[] Scales = ["", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ"];

    internal static string MoneyInWords(decimal amount)
    {
        var value = (long)decimal.Round(Math.Abs(amount), 0);
        if (value == 0) return "Không đồng.";
        var groups = new List<int>();
        for (var v = value; v > 0; v /= 1000) groups.Add((int)(v % 1000));
        var words = new List<string>();
        bool started = false;
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            if (groups[i] == 0) continue;
            words.Add(ReadGroup(groups[i], started));
            if (Scales[i].Length > 0) words.Add(Scales[i]);
            started = true;
        }
        var text = string.Join(" ", words) + " đồng.";
        return char.ToUpper(text[0], Vi) + text[1..];
    }

    private static string ReadGroup(int n, bool full)
    {
        int h = n / 100, t = n / 10 % 10, u = n % 10;
        var parts = new List<string>();
        if (full || h > 0) parts.Add($"{Digits[h]} trăm");
        if (t == 0)
        {
            if (u > 0 && parts.Count > 0) parts.Add("linh");
        }
        else parts.Add(t == 1 ? "mười" : $"{Digits[t]} mươi");
        if (u > 0)
            parts.Add(u == 1 && t > 1 ? "mốt" : u == 5 && t > 0 ? "lăm" : Digits[u]);
        return string.Join(" ", parts);
    }
}
