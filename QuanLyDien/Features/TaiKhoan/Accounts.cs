using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Features;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    private static readonly Role[] AccountRoles = [Role.Admin, Role.Manager, Role.Reader, Role.Clerk, Role.Cashier];
    private const string ActiveLabel = "Đang hoạt động";
    private const string LockedLabel = "Ngừng hoạt động";

    internal GridPage Accounts()
    {
        var page = new GridPage("Tài khoản nhân viên",
            "tên đăng nhập hoặc họ tên",
            [new("Tên đăng nhập", Weight: 110), new("Họ tên", Weight: 150), new("Vai trò", Weight: 120),
                new("Trạng thái", Badge: true)],
            () => operations.Accounts().Select(a =>
            {
                var role = OperationsService.RoleOf(a.RoleCode);
                var status = a.Active ? ActiveLabel : LockedLabel;
                var self = a.Id == operations.CurrentUserId;
                DetailField[] fields = [new("Tên đăng nhập", a.Login), new("Họ tên", a.Name), new("Vai trò", role.Label())];
                if (self) fields = [.. fields, new("Ghi chú", "Tài khoản đang đăng nhập")];
                var sections = new List<DetailSection> { new("Tài khoản", fields) };
                if (role == Role.Reader)
                    sections.Add(new($"Tuyến được giao{(a.LatestPeriod is null ? "" : $" · kỳ {a.LatestPeriod}")}",
                        [new("Danh sách", a.Routes.Count == 0 ? "Chưa được giao tuyến" : string.Join("\n", a.Routes))]));
                return new GridRow(a.Id, [a.Login, a.Name, role.Label(), status],
                    new(a.Name, a.Login, status, null, sections.ToArray()),
                    [new("Chỉnh sửa", () => EditAccount(a), true), new("Đặt lại mật khẩu", () => ResetPassword(a))]);
            }),
            new GridAction("Tạo tài khoản", CreateAccount, true));

        page.FilterColumn("Mọi vai trò", 2);
        page.FilterColumn("Mọi trạng thái", 3);
        return page;
    }

    private void CreateAccount() => Edit("Tạo tài khoản",
        [new("Tên đăng nhập (chữ thường không dấu, số, . hoặc _)"), new("Họ tên"),
         new("Vai trò", Role.Reader.Label(), AccountRoles.Select(r => r.Label()).ToArray()),
         new("Mật khẩu (ít nhất 6 ký tự)", Secret: true), new("Nhập lại mật khẩu", Secret: true)],
        values =>
        {
            if (values[3] != values[4]) return "Hai lần nhập mật khẩu không khớp.";
            operations.CreateAccount(values[0], values[1], AccountRoles.Single(r => r.Label() == values[2]), values[3]);
            return null;
        });

    private void EditAccount(UserAccount account)
    {
        var role = OperationsService.RoleOf(account.RoleCode);
        Edit($"Chỉnh sửa tài khoản • {account.Login}",
            [new("Họ tên", account.Name),
             new("Vai trò", role.Label(), AccountRoles.Select(r => r.Label()).ToArray()),
             new("Trạng thái", account.Active ? ActiveLabel : LockedLabel, [ActiveLabel, LockedLabel])],
            values =>
            {
                operations.UpdateAccount(account, values[0], AccountRoles.Single(r => r.Label() == values[1]),
                    values[2] == ActiveLabel);
                return null;
            });
    }

    private void ResetPassword(UserAccount account) => Edit($"Đặt lại mật khẩu • {account.Login}",
        [new("Mật khẩu mới (ít nhất 6 ký tự)", Secret: true), new("Nhập lại mật khẩu mới", Secret: true)],
        values =>
        {
            if (values[0] != values[1]) return "Hai lần nhập mật khẩu không khớp.";
            operations.ResetPassword(account, values[0]);
            return null;
        });
}
