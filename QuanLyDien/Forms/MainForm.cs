using QuanLyDien.DemoData;
using QuanLyDien.Ui;
using QuanLyDien.Features;
using QuanLyDien.Features.DangNhap;

namespace QuanLyDien.Forms;

internal sealed partial class MainForm : Form
{
    internal bool LoggedOut { get; private set; }

    public MainForm() => InitializeComponent();

    internal MainForm(UserSession session, OperationsService operations) : this()
    {
        var role = session.Role;
        profile.Width = 340;
        profile.Text = $"{session.FullName} · {role.Label()}";
        var pages = new FeaturePages(this, role, operations);
        if (role != Role.Reader)
        {
            AddPage("Hồ sơ", pages.Customers);
            AddPage("Công tơ", pages.Meters);
            AddPage("Hợp đồng", pages.Contracts);
        }
        if (role is Role.Manager or Role.Admin) AddPage("Biểu giá", pages.Tariffs);
        if (role is Role.Manager or Role.Admin) AddPage("Kỳ ghi điện", pages.Periods);
        if (role != Role.Cashier) AddPage("Chỉ số", pages.Readings);
        if (role != Role.Reader) AddPage("Hóa đơn", pages.Invoices);
        if (role is Role.Manager or Role.Clerk or Role.Admin) AddPage("Điều chỉnh", pages.Adjustments);
        if (role is Role.Manager or Role.Admin) AddPage("Báo cáo", pages.Report);
        if (role is Role.Manager or Role.Admin) AddPage("Doanh thu", pages.Revenue);
        if (role is Role.Manager or Role.Admin) AddPage("Tài khoản", pages.Accounts);
        logout.Click += (_, _) => { LoggedOut = true; Close(); };
        SelectPage((Button)menu.Controls[0], (Func<GridPage>)menu.Controls[0].Tag!);
    }

    private void AddPage(string label, Func<GridPage> create)
    {
        var button = Theme.Button(label);
        button.Tag = create;
        button.Click += (_, _) => SelectPage(button, create);
        menu.Controls.Add(button);
    }

    private void SelectPage(Button button, Func<GridPage> create)
    {
        foreach (Button item in menu.Controls)
        {
            item.BackColor = item == button ? Theme.Blue : Color.White;
            item.ForeColor = item == button ? Color.White : Theme.Navy;
        }
        var page = create();
        foreach (Control old in content.Controls.Cast<Control>().ToArray()) old.Dispose();
        page.Dock = DockStyle.Fill;
        content.Controls.Add(page);
    }
}
