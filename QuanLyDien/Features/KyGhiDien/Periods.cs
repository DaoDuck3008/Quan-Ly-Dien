using QuanLyDien.Data.Repositories;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Periods()
    {
        var page = new GridPage("Kỳ ghi điện và phân công tuyến",
            "kỳ ghi (MM/yyyy) hoặc mã tuyến",
            [new("Kỳ ghi điện", "MM/yyyy"), new("Ngày bắt đầu", "dd/MM/yyyy"), new("Ngày kết thúc", "dd/MM/yyyy"),
                "Số tuyến", new("Trạng thái", Badge: true)],
            () => operations.Periods().Select(p =>
            {
                var status = p.Assignments.Count == 0 ? "Chưa phân công" : "Đã phân công";
                return new GridRow(p.Id, [p.Month, p.Start, p.End, p.Assignments.Count, status],
                    new($"Kỳ {Month(p.Month)}", $"Kỳ ghi số {p.Id}", status, null,
                    [
                        new("Thời gian ghi", [new("Bắt đầu", Date(p.Start)), new("Kết thúc", Date(p.End))]),
                        p.Assignments.Count == 0
                            ? new("Phân công tuyến", [new("Danh sách", "Chưa có tuyến được giao")])
                            : new("Phân công tuyến", [], new(["Tuyến", "Nhân viên"],
                                p.Assignments.Select(a => new[] { a.Route, a.Employee }).ToArray()))
                    ]),
                    [new("Phân công tuyến", () => Assign(p), true)],
                    p.Assignments.Select(a => new GridOption(a.RouteId, a.Route)).ToArray());
            }),
            new GridAction("Tạo kỳ ghi điện", CreatePeriod, true));
        page.AddFilter("Tất cả năm", row => YearOption((DateTime)row.Cells[0]!));
        page.FilterRoutes();
        page.FilterColumn("Tình trạng phân công", 4);
        return page;
    }

    private void CreatePeriod() => Edit("Tạo kỳ ghi điện",
        [new("Ngày bắt đầu (dd/MM/yyyy)"), new("Ngày kết thúc (dd/MM/yyyy)")],
        values =>
        {
            if (!ParseDate(values[0], out DateTime start) || !ParseDate(values[1], out DateTime end))
                return "Nhập ngày bắt đầu và ngày kết thúc hợp lệ.";
            operations.CreatePeriod(start, end);
            return null;
        });

    private void Assign(BillingPeriod period)
    {
        var routes = operations.Routes();
        var staff = operations.Readers();
        if (routes.Count == 0 || staff.Count == 0)
        {
            Notice("Cần ít nhất một tuyến và một nhân viên ghi điện đang hoạt động.");
            return;
        }
        Edit($"Phân công tuyến • {Month(period.Month)}",
            [new("Tuyến ghi điện", Choices: routes.Select(r => r.Label).ToArray()),
             new("Nhân viên", Choices: staff.Select(r => r.Label).ToArray())],
            values =>
            {
                operations.Assign(period.Id, routes.Single(r => r.Label == values[0]).Id,
                    staff.Single(r => r.Label == values[1]).Id);
                return null;
            });
    }
}
