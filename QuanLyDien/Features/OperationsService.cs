using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Domain;
using QuanLyDien.Features.DangNhap;

namespace QuanLyDien.Features;

internal sealed class OperationsService(OperationsRepository repository, UserSession session)
{
    internal bool CanEditProfiles => session.Role is Role.Admin or Role.Manager or Role.Clerk;

    private void RequireManager()
    {
        if (session.Role is not (Role.Manager or Role.Admin)) throw new InvalidOperationException("Chỉ quản lý chi nhánh được thực hiện thao tác này.");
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
        RequireProfileViewer();
        return repository.Profiles();
    }

    internal List<MeterProfile> Meters()
    {
        RequireProfileViewer();
        return repository.Meters();
    }

    internal List<ContractProfile> Contracts()
    {
        RequireProfileViewer();
        return repository.Contracts();
    }

    private void RequireProfileViewer()
    {
        if (session.Role == Role.Reader) throw new InvalidOperationException("Bạn không có quyền xem hồ sơ điện.");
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
        TariffGroup group, string meter, decimal initial, DateTime effective, CustomerExtra? extra = null)
    {
        RequireProfileEditor();
        if (name.Length is < 1 or > 100 || address.Length is < 1 or > 250 || phone?.Length > 20)
            throw new InvalidOperationException("Nhập họ tên, địa chỉ và số điện thoại đúng độ dài.");
        if (extra is not null) ValidateExtra(extra);
        if (point is int id)
        {
            repository.EditProfile(id, name, address, phone, route, extra);
            return;
        }
        if (contract.Length is < 1 or > 30 || meter.Length is < 1 or > 50
            || initial is < 0 or > 999999999.999m || decimal.Round(initial, 3) != initial)
            throw new InvalidOperationException("Kiểm tra mã hợp đồng, serial và chỉ số ban đầu.");
        repository.CreateProfile(name, address, phone, route, contract, group, meter, initial, effective,
            extra ?? new(null, null, null, null));
    }

    private static void ValidateExtra(CustomerExtra extra)
    {
        if (extra.IdNumber is { } id && (id.Length != 12 || !id.All(char.IsAsciiDigit)))
            throw new InvalidOperationException("Số định danh (CCCD) gồm đúng 12 chữ số.");
        if (extra.Passport is { } passport && (passport.Length is < 6 or > 20 || !passport.All(char.IsAsciiLetterOrDigit)))
            throw new InvalidOperationException("Số hộ chiếu dài 6–20 ký tự, chỉ gồm chữ và số.");
        if (extra.BankAccount is { } account && (account.Length is < 6 or > 20 || !account.All(char.IsAsciiDigit)))
            throw new InvalidOperationException("Số tài khoản ngân hàng gồm 6–20 chữ số.");
        if ((extra.BankAccount is null) != (extra.Bank is null) || extra.Bank?.Length > 150)
            throw new InvalidOperationException("Nhập cả số tài khoản và tên ngân hàng, hoặc để trống cả hai.");
    }

    internal void SetProfileActive(ElectricProfile profile, bool active)
    {
        RequireProfileEditor();
        if (active) repository.ResumePoint(profile.PointId);
        else repository.StopPoint(profile.PointId);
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

    internal void TakePayment(BillingInvoice invoice, string method)
    {
        RequireRole(Role.Cashier);
        if (invoice.Balance <= 0)
            throw new InvalidOperationException("Hóa đơn đã thanh toán đủ, không cần thu thêm.");
        if (method is not ("Tiền mặt" or "Chuyển khoản"))
            throw new InvalidOperationException("Chọn hình thức thu tiền hợp lệ.");
        repository.TakePayment(session.Id, invoice.Id, invoice.Balance, method);
    }

    internal (BillingInvoice Invoice, InvoicePrintInfo Info, SellerInfo Seller) InvoiceForPrint(int invoiceId)
    {
        RequireRole(Role.Cashier);
        var invoice = repository.Invoices().SingleOrDefault(i => i.Id == invoiceId)
            ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại.");
        if (invoice.PendingAdjustment)
            throw new InvalidOperationException("Hóa đơn đang chờ duyệt điều chỉnh, chưa in được.");
        var info = repository.InvoicePrintInfo(invoiceId)
            ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại.");
        return (invoice, info, repository.Seller());
    }

    internal List<AdjustmentRequest> Adjustments()
    {
        if (session.Role is not (Role.Clerk or Role.Manager or Role.Admin))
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

    internal List<RevenuePeriod> Revenue()
    {
        RequireManager();
        return repository.Revenue();
    }

    internal List<RevenueTier> RevenueByTier()
    {
        RequireManager();
        return repository.RevenueByTier();
    }

    internal List<RevenueRoute> RevenueByRoute()
    {
        RequireManager();
        return repository.RevenueByRoute();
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

    internal int CurrentUserId => session.Id;

    internal List<UserAccount> Accounts()
    {
        RequireManager();
        return repository.Accounts();
    }

    internal void CreateAccount(string login, string name, Role role, string password)
    {
        RequireManager();
        if (login.Length is < 3 or > 50 || !login.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '.' or '_'))
            throw new InvalidOperationException("Tên đăng nhập dài 3–50 ký tự, chỉ gồm chữ thường không dấu, số, dấu chấm hoặc gạch dưới.");
        ValidateAccountName(name);
        ValidatePassword(password);
        repository.CreateAccount(login, name, RoleCode(role), AuthenticationService.HashPassword(password));
    }

    internal void UpdateAccount(UserAccount account, string name, Role role, bool active)
    {
        RequireManager();
        ValidateAccountName(name);
        repository.UpdateAccount(session.Id, account.Id, name, RoleCode(role), active);
    }

    internal void ResetPassword(UserAccount account, string password)
    {
        RequireManager();
        ValidatePassword(password);
        repository.ResetPassword(account.Id, AuthenticationService.HashPassword(password));
    }

    internal static byte RoleCode(Role role) => role switch
    {
        Role.Manager => 1,
        Role.Reader => 2,
        Role.Clerk => 3,
        Role.Cashier => 4,
        Role.Admin => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    internal static Role RoleOf(byte code) => code switch
    {
        1 => Role.Manager,
        2 => Role.Reader,
        3 => Role.Clerk,
        4 => Role.Cashier,
        5 => Role.Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };

    private static void ValidateAccountName(string name)
    {
        if (name.Length is < 1 or > 100) throw new InvalidOperationException("Nhập họ tên, tối đa 100 ký tự.");
    }

    private static void ValidatePassword(string password)
    {
        if (password.Length is < 6 or > 100) throw new InvalidOperationException("Mật khẩu dài từ 6 đến 100 ký tự.");
    }

    private void RequireRole(Role required)
    {
        if (session.Role != required && session.Role != Role.Admin)
            throw new InvalidOperationException("Tài khoản không có quyền thực hiện thao tác này.");
    }

    private static void ValidateReading(decimal value)
    {
        if (value is < 0 or > 999999999.999m || decimal.Round(value, 3) != value)
            throw new InvalidOperationException("Chỉ số phải không âm, có tối đa 9 chữ số nguyên và 3 chữ số thập phân.");
    }
}
