using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Invoices()
    {
        var page = new GridPage("Hóa đơn và thanh toán",
            ["Mã hóa đơn", new("Kỳ", "MM/yyyy"), new("Khách hàng", Weight: 140), new("Tổng tiền (đ)", "N0"),
                new("Còn phải thu (đ)", "N0"), new("Trạng thái", Badge: true)],
            () => operations.Invoices().Select(i =>
            {
                var status = i.PendingAdjustment ? "Chờ điều chỉnh" : i.Balance == 0 ? "Đã thanh toán"
                    : i.Paid > 0 ? "Thanh toán một phần" : "Chưa thanh toán";
                return new GridRow(i.Id, [i.Code, i.Month, i.Customer, i.Total, i.Balance, status],
                    InvoiceDetails(i, status), InvoiceActions(i));
            }));
        page.FilterColumn("Tất cả kỳ", 1);
        page.FilterColumn("Mọi trạng thái", 5);
        return page;
    }

    private static RecordDetails InvoiceDetails(BillingInvoice invoice, string status) =>
        new(invoice.Code, $"{invoice.Customer} · Kỳ {Month(invoice.Month)}", status,
            new("Còn phải thu", Money(invoice.Balance)),
        [
            new("Thông tin hóa đơn", [new("Hợp đồng", invoice.Contract), new("Lập ngày", Date(invoice.IssuedAt)),
                new("Biểu giá áp dụng", invoice.Tariff)]),
            new("Tiền điện và thuế", [new("Trước thuế", Money(invoice.Subtotal)),
                new($"Thuế ({invoice.TaxRate:0.##}%)", Money(invoice.Tax)), new("Tổng tiền", Money(invoice.Total))],
                invoice.Lines.Count == 0 ? null : new(["Bậc", "kWh", "Đơn giá (đ)", "Thành tiền (đ)"], invoice.Lines
                    .Select(line => new[] { line.Level.ToString(), Counts(line.Usage), line.Rate.ToString("N0"), line.Amount.ToString("N0") }).ToArray())),
            new("Thanh toán", [new("Đã thu", Money(invoice.Paid))],
                invoice.Payments.Count == 0 ? null : new(["Ngày thu", "Hình thức", "Số tiền (đ)"], invoice.Payments
                    .Select(payment => new[] { Date(payment.Date), payment.Method ?? "—", payment.Amount.ToString("N0") }).ToArray()))
        ]);

    private GridAction[] InvoiceActions(BillingInvoice invoice)
    {
        if (invoice.PendingAdjustment) return [];
        if (role == Role.Cashier && invoice.Balance > 0) return [new("Thu tiền", () => Pay(invoice), true)];
        if (role == Role.Clerk && invoice.Paid == 0) return [new("Yêu cầu điều chỉnh", () => RequestAdjustment(invoice), true)];
        return [];
    }

    private void Pay(BillingInvoice invoice) => Edit($"Thu tiền · {invoice.Code}",
        [new("Số tiền thu (đ)", invoice.Balance.ToString("0")), new("Hình thức", "Tiền mặt", ["Tiền mặt", "Chuyển khoản"])],
        values =>
        {
            if (!long.TryParse(values[0], out long amount)) return "Nhập số tiền nguyên đồng.";
            operations.TakePayment(invoice, amount, values[1]);
            return null;
        });
}
