using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Adjustments()
    {
        var page = new GridPage("Yêu cầu điều chỉnh chỉ số",
            "mã hóa đơn, mã công tơ, khách hàng",
            ["Hóa đơn", new("Khách hàng", Weight: 145), "Chỉ số cũ", "Chỉ số đề nghị", new("Trạng thái", Badge: true)],
            () => operations.Adjustments().Select(r =>
            {
                var status = r.Status switch
                {
                    AdjustmentStatus.Pending => "Chờ duyệt",
                    AdjustmentStatus.Approved => "Đã duyệt",
                    _ => "Từ chối"
                };
                return new GridRow(r.Id, [r.InvoiceCode, r.Customer, r.Original, r.Proposed, status],
                    new(r.InvoiceCode, r.Customer, status, null,
                    [
                        new("Hóa đơn liên quan", [new("Kỳ ghi", Month(r.Month)), new("Công tơ", r.Serial)]),
                        new("Nội dung điều chỉnh", [new("Chỉ số cũ", Counts(r.Original)),
                            new("Chỉ số đề nghị", Counts(r.Proposed)), new("Lý do", r.Reason),
                            new("Người yêu cầu", r.RequestedBy), new("Ngày yêu cầu", Date(r.RequestedAt))]),
                        new("Kết quả duyệt", [new("Người xử lý", r.ReviewedBy), new("Lý do từ chối", r.ReviewNote)])
                    ]),
                    (role is Role.Manager or Role.Admin) && r.Status == AdjustmentStatus.Pending
                        ? [new("Duyệt", () => Review(r, true), true), new("Từ chối", () => Review(r, false))] : []);
            }));
        page.FilterColumn("Mọi trạng thái", 4);
        return page;
    }

    private void RequestAdjustment(BillingInvoice invoice) => Edit($"Yêu cầu điều chỉnh · {invoice.Code}",
        [new("Chỉ số cuối đề nghị", invoice.EndReading.ToString("0.###")), new("Lý do")], values =>
        {
            if (!TryDecimal(values[0], out decimal proposed) || proposed == invoice.EndReading)
                return "Nhập chỉ số đề nghị khác chỉ số hiện tại.";
            operations.RequestAdjustment(invoice, proposed, values[1]);
            return null;
        });

    private void Review(AdjustmentRequest request, bool approve)
    {
        if (!approve)
        {
            Edit("Từ chối điều chỉnh", [new("Lý do từ chối")], values =>
            {
                operations.ReviewAdjustment(request, false, values[0]);
                return null;
            });
            return;
        }
        if (!Confirm($"Duyệt chỉ số {Counts(request.Proposed)} và tính lại hóa đơn {request.InvoiceCode}?")) return;
        RunBusinessAction(() => operations.ReviewAdjustment(request, true));
    }
}
