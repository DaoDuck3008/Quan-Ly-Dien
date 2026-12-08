using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Domain;
using QuanLyDien.Features.DangNhap;

namespace QuanLyDien.Features;

internal sealed class OperationsService(OperationsRepository repository, UserSession session)
{
    internal bool CanEditProfiles => session.Role is Role.Manager or Role.Clerk;

    private void RequireManager()
    {
        if (session.Role != Role.Manager) throw new InvalidOperationException("Chỉ quản lý chi nhánh được thực hiện thao tác này.");
    }

    private void RequireProfileEditor()
    {
        if (!CanEditProfiles) throw new InvalidOperationException("Bạn không có quyền thay đổi hồ sơ điện.");
    }

    internal List<Option> Routes()
    {
        RequireProfileEditor();
        return repository.Routes();
    }

    internal List<Option> Readers()
    {
        RequireManager();
        return repository.Readers();
    }

    internal List<ElectricProfile> Profiles()
    {
        if (session.Role == Role.Reader) throw new InvalidOperationException("Bạn không có quyền xem hồ sơ điện.");
        return repository.Profiles();
    }

    internal List<RatingPlan> Tariffs()
    {
        RequireManager();
        return repository.Tariffs();
    }

    internal List<BillingPeriod> Periods()
    {
        RequireManager();
        return repository.Periods();
    }

    internal void CreatePeriod(DateTime start, DateTime end)
    {
        RequireManager();
        if (end < start) throw new InvalidOperationException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        repository.SavePeriod(start, end);
    }

    internal void Assign(int period, int route, int employee)
    {
        RequireManager();
        repository.Assign(period, route, employee);
    }

    internal void SaveTariff(int? id, string name, TariffGroup group, DateTime start, DateTime? end, decimal tax, decimal[] rates)
    {
        RequireManager();
        if (name.Length is < 1 or > 100 || end < start || tax is < 0 or > 100
            || rates.Length != 5 || rates.Any(rate => rate <= 0 || rate > 9999999999.99m || decimal.Round(rate, 2) != rate)
            || decimal.Round(tax, 2) != tax)
            throw new InvalidOperationException("Kiểm tra tên, ngày hiệu lực, thuế suất và 5 đơn giá.");
        repository.SaveTariff(id, name, group, start, end, tax, rates);
    }

    internal void SaveProfile(int? point, string name, string address, string? phone, int route, string contract,
        TariffGroup group, string meter, decimal initial, DateTime effective)
    {
        RequireProfileEditor();
        if (name.Length is < 1 or > 100 || address.Length is < 1 or > 250 || phone?.Length > 20)
            throw new InvalidOperationException("Nhập họ tên, địa chỉ và số điện thoại đúng độ dài.");
        if (point is int id)
        {
            repository.EditProfile(id, name, address, phone, route);
            return;
        }
        if (contract.Length is < 1 or > 30 || meter.Length is < 1 or > 50
            || initial is < 0 or > 999999999.999m || decimal.Round(initial, 3) != initial)
            throw new InvalidOperationException("Kiểm tra mã hợp đồng, serial và chỉ số ban đầu.");
        repository.CreateProfile(name, address, phone, route, contract, group, meter, initial, effective);
    }

    internal List<MeterReading> Readings()
    {
        if (session.Role == Role.Cashier)
            throw new InvalidOperationException("Thu ngân không có quyền xem danh sách ghi chỉ số.");
        return repository.Readings(session.Role == Role.Reader ? session.Id : null);
    }

    internal void RecordReading(MeterReading row, decimal end, string note)
    {
        RequireRole(Role.Reader);
        ValidateReading(end);
        if (note.Length > 250) throw new InvalidOperationException("Ghi chú tối đa 250 ký tự.");
        repository.RecordReading(session.Id, row, end, note);
    }

    internal void ReviewReading(MeterReading row, bool approve, string? reason = null)
    {
        RequireRole(Role.Clerk);
        if (row.Id is not int id || row.End is not decimal end)
            throw new InvalidOperationException("Bản ghi chưa có chỉ số cuối kỳ.");
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Length > 250))
            throw new InvalidOperationException("Nhập lý do trả lại, tối đa 250 ký tự.");
        repository.ReviewReading(session.Id, id, end, approve, reason);
    }

    internal List<BillingInvoice> Invoices()
    {
        if (session.Role == Role.Reader)
            throw new InvalidOperationException("Nhân viên ghi điện không có quyền xem hóa đơn.");
        return repository.Invoices();
    }

    internal void TakePayment(BillingInvoice invoice, decimal amount, string method)
    {
        RequireRole(Role.Cashier);
        if (amount <= 0 || amount > invoice.Balance || decimal.Truncate(amount) != amount)
            throw new InvalidOperationException("Nhập số tiền nguyên đồng trong phạm vi số còn phải thu.");
        if (method is not ("Tiền mặt" or "Chuyển khoản"))
            throw new InvalidOperationException("Chọn hình thức thu tiền hợp lệ.");
        repository.TakePayment(session.Id, invoice.Id, amount, method);
    }

    internal List<AdjustmentRequest> Adjustments()
    {
        if (session.Role is not (Role.Clerk or Role.Manager))
            throw new InvalidOperationException("Bạn không có quyền xem yêu cầu điều chỉnh.");
        return repository.Adjustments();
    }

    internal void RequestAdjustment(BillingInvoice invoice, decimal proposed, string reason)
    {
        RequireRole(Role.Clerk);
        ValidateReading(proposed);
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            throw new InvalidOperationException("Nhập lý do điều chỉnh, tối đa 500 ký tự.");
        repository.RequestAdjustment(session.Id, invoice, proposed, reason);
    }

    internal void ReviewAdjustment(AdjustmentRequest request, bool approve, string? reason = null)
    {
        RequireManager();
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
            throw new InvalidOperationException("Nhập lý do từ chối, tối đa 500 ký tự.");
        repository.ReviewAdjustment(session.Id, request, approve, reason);
    }

    internal List<PeriodReport> Reports()
    {
        RequireManager();
        return repository.Reports();
    }

    internal List<RouteReport> RouteReports()
    {
        RequireManager();
        return repository.RouteReports();
    }

    private void RequireRole(Role required)
    {
        if (session.Role != required)
            throw new InvalidOperationException("Tài khoản không có quyền thực hiện thao tác này.");
    }

    private static void ValidateReading(decimal value)
    {
        if (value is < 0 or > 999999999.999m || decimal.Round(value, 3) != value)
            throw new InvalidOperationException("Chỉ số phải không âm, có tối đa 9 chữ số nguyên và 3 chữ số thập phân.");
    }
}
