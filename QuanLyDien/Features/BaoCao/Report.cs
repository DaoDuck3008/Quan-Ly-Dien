using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Report()
    {
        var dashboard = new ReportDashboard();
        var page = new GridPage("Báo cáo cuối kỳ",
            "kỳ ghi (MM/yyyy)",
            [new("Kỳ ghi điện", "MM/yyyy"), "Đã ghi", "Số công tơ", "Hóa đơn",
                new("Sản lượng (kWh)", "#,0.###"), new("Phải thu (đ)", "N0"), new("Đã thu (đ)", "N0"), new("Còn phải thu (đ)", "N0")],
            () =>
            {
                var reports = operations.Reports();
                dashboard.SetData(reports, operations.RouteReports());
                return reports.Select(p =>
                {
                    decimal balance = p.Total - p.Paid;
                    var status = p.Invoices == 0 ? "Chưa có hóa đơn" : balance == 0 ? "Đã thu đủ" : "Còn phải thu";
                    return new GridRow(p.Month, [p.Month, p.Recorded, p.Meters, p.Invoices, p.Usage, p.Total, p.Paid, balance],
                        new($"Kỳ {Month(p.Month)}", $"{Date(p.Start)} – {Date(p.End)}", status, new("Còn phải thu", Money(balance)),
                        [
                            new("Tiến độ ghi", [new("Công tơ đã ghi", $"{p.Recorded}/{p.Meters}")]),
                            new("Sản lượng và hóa đơn", [new("Sản lượng đã lập hóa đơn", $"{Counts(p.Usage)} kWh"),
                                new("Số hóa đơn", Counts(p.Invoices))]),
                            new("Tổng hợp thu tiền", [new("Phải thu", Money(p.Total)), new("Đã thu", Money(p.Paid)),
                                new("Còn phải thu", Money(balance))])
                        ]), []);
                });
            });
        page.AddFilter("Tất cả năm", row => YearOption((DateTime)row.Cells[0]!));
        page.AddFilter("Tất cả tháng", row =>
        {
            var month = ((DateTime)row.Cells[0]!).Month;
            return [new(month, $"Tháng {month:00}")];
        });
        page.SetOverview(dashboard, 58);
        page.SelectionChanged += row => dashboard.Select(row?.Item as DateTime?);
        dashboard.PeriodClicked += month => page.SelectItem(month);
        dashboard.Select(page.SelectedRow?.Item as DateTime?);
        return page;
    }
}
