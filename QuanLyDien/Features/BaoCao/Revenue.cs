using QuanLyDien.Data.Repositories;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    /// <summary>Báo cáo doanh thu theo kỳ: chỉ tính các hóa đơn đã lập; doanh thu là tiền điện trước thuế.</summary>
    internal GridPage Revenue()
    {
        List<RevenueTier> tiers = [];
        List<RevenueRoute> routes = [];
        var page = new GridPage("Báo cáo doanh thu",
            "kỳ ghi (MM/yyyy), tuyến",
            [new("Kỳ ghi điện", "MM/yyyy"), "Hóa đơn", new("Sản lượng (kWh)", "#,0.###"),
                new("Doanh thu (đ)", "N0"), new("Thuế GTGT (đ)", "N0"), new("Phải thu (đ)", "N0"), new("Đã thu (đ)", "N0")],
            () =>
            {
                var periods = operations.Revenue();
                tiers = operations.RevenueByTier();
                routes = operations.RevenueByRoute();
                return periods.Select(p => new GridRow(p.Month,
                    [p.Month, p.Invoices, p.Usage, p.Subtotal, p.Tax, p.Total, p.Paid],
                    RevenueDetails(p, tiers.Where(t => t.Month == p.Month).ToList(),
                        routes.Where(r => r.Month == p.Month).ToList()), []));
            });
        page.AddFilter("Tất cả năm", row => YearOption((DateTime)row.Cells[0]!));
        page.AddFilter("Tất cả tháng", row =>
        {
            var month = ((DateTime)row.Cells[0]!).Month;
            return [new(month, $"Tháng {month:00}")];
        });
        return page;
    }

    private static RecordDetails RevenueDetails(RevenuePeriod period, List<RevenueTier> tiers, List<RevenueRoute> routes)
    {
        decimal balance = period.Total - period.Paid;
        decimal other = period.Paid - period.Cash - period.Transfer;
        string Share(decimal amount) => period.Subtotal == 0 ? "—" : $"{amount / period.Subtotal:P1}";

        var collected = new List<DetailField>
        {
            new("Phải thu", Money(period.Total)), new("Đã thu", Money(period.Paid)), new("Còn phải thu", Money(balance)),
            new("Tiền mặt", Money(period.Cash)), new("Chuyển khoản", Money(period.Transfer))
        };
        if (other != 0) collected.Add(new("Hình thức khác", Money(other)));

        return new($"Kỳ {Month(period.Month)}", $"{period.Invoices:N0} hóa đơn · {Counts(period.Usage)} kWh",
            balance == 0 ? "Đã thu đủ" : "Còn phải thu", new("Doanh thu trước thuế", Money(period.Subtotal)),
        [
            new("Doanh thu theo bậc giá", [],
                new(["Bậc", "kWh", "Doanh thu (đ)", "Tỷ trọng"], tiers.Select(t => new[]
                    { t.Level.ToString(), Counts(t.Usage), t.Amount.ToString("N0"), Share(t.Amount) }).ToArray())),
            new("Doanh thu theo tuyến", [],
                new(["Tuyến", "Hóa đơn", "Doanh thu (đ)", "Tỷ trọng"], routes.Select(r => new[]
                    { r.Route, r.Invoices.ToString("N0"), r.Subtotal.ToString("N0"), Share(r.Subtotal) }).ToArray())),
            new("Thu tiền", collected.ToArray())
        ]);
    }
}
