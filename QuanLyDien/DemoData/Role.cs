namespace QuanLyDien.DemoData;

internal enum Role { Manager, Reader, Clerk, Cashier, Admin }

internal static class RoleDisplay
{
    internal static string Label(this Role role) => role switch
    {
        Role.Admin => "Admin",
        Role.Manager => "Quản lý chi nhánh",
        Role.Reader => "Nhân viên ghi điện",
        Role.Clerk => "Nhân viên nghiệp vụ",
        Role.Cashier => "Thu ngân",
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}
