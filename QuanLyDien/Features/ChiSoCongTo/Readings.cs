using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Readings()
    {
        var page = new GridPage("Ghi và xác nhận chỉ số công tơ",
            "mã công tơ, khách hàng, mã tuyến",
            [new("Mã công tơ", Weight: 135), new("Khách hàng", Weight: 165), new("Tuyến", Weight: 150), new("Kỳ", "MM/yyyy"), "Chỉ số đầu",
                "Chỉ số cuối", "kWh", new("Trạng thái", Badge: true)],
            () => operations.Readings().Select(r => new GridRow((r.PeriodId, r.MeterId),
                [r.Serial, r.Customer, r.Route.Label, r.Month, r.Start, r.End, r.Usage, Status(r.Status)],
                new(r.Customer, $"{r.Serial} · Kỳ {Month(r.Month)}", Status(r.Status),
                    r.Usage is decimal usage ? new("Sản lượng", $"{Counts(usage)} kWh") : null,
                [
                    new("Điểm sử dụng", [new("Địa chỉ", r.Address), new("Tuyến", r.Route.Label)]),
                    new("Chỉ số công tơ", [new("Đầu kỳ", Counts(r.Start)), new("Cuối kỳ", Counts(r.End))]),
                    new("Ghi và kiểm tra", [new("Nhân viên ghi", r.RecordedBy),
                        new("Ngày ghi", r.RecordedOn is DateTime date ? Date(date) : null),
                        new("Ghi chú", r.Note), new("Lý do trả lại", r.ReturnReason)])
                ]),
                ReadingActions(r), [new(r.Route.Id, r.Route.Label)])));
        page.FilterColumn("Tất cả kỳ", 3);
        page.FilterRoutes();
        page.FilterColumn("Mọi trạng thái", 7);
        return page;
    }

    private GridAction[] ReadingActions(MeterReading row)
    {
        if ((role is Role.Reader or Role.Admin) && row.Status is ReadingStatus.New or ReadingStatus.Returned)
            return [new("Nhập chỉ số", () => EnterReading(row), true)];
        if ((role is Role.Clerk or Role.Admin) && row.Status == ReadingStatus.Pending)
            return [new("Xác nhận", () => ApproveReading(row), true), new("Trả lại", () => ReturnReading(row))];
        return [];
    }

    private void EnterReading(MeterReading row) => Edit($"Nhập chỉ số · {row.Serial}",
        [new($"Chỉ số cuối kỳ (đầu kỳ {Counts(row.Start)})", row.End?.ToString("0.###") ?? ""), new("Ghi chú", row.Note ?? "")],
        values =>
        {
            if (!TryDecimal(values[0], out decimal end) || end < row.Start)
                return "Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ.";
            operations.RecordReading(row, end, values[1]);
            return null;
        });

    private void ReturnReading(MeterReading row) => Edit("Trả lại chỉ số", [new("Lý do trả lại")], values =>
    {
        operations.ReviewReading(row, false, values[0]);
        return null;
    });

    private void ApproveReading(MeterReading row)
    {
        if (!Confirm($"Xác nhận {Counts(row.Usage)} kWh và lập hóa đơn cho {row.Customer}?")) return;
        RunBusinessAction(() => operations.ReviewReading(row, true));
    }
}
