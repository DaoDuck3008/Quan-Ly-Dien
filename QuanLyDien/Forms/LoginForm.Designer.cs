using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class LoginForm
{
    private TextBox usernameBox = null!, passwordBox = null!;
    private Button enter = null!;
    private Label message = null!;

    private void InitializeComponent()
    {
        Text = "EVN • Đăng nhập";
        Font = new Font("Segoe UI", 11);
        ForeColor = Theme.Navy;
        BackColor = Theme.Canvas;
        ClientSize = new Size(448, 337);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(30),
            FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var title = new Label { Text = "EVN  |  Quản lý điện", AutoSize = true, ForeColor = Theme.Navy,
            Font = new Font("Segoe UI", 23, FontStyle.Bold), Margin = new Padding(0, 0, 0, 17) };
        usernameBox = new TextBox { Width = 380, MaxLength = 50, Margin = new Padding(0, 3, 0, 12),
            AccessibleName = "Tên đăng nhập" };
        passwordBox = new TextBox { Width = 380, MaxLength = 128, UseSystemPasswordChar = true,
            Margin = new Padding(0, 3, 0, 8), AccessibleName = "Mật khẩu" };
        message = new Label { Width = 380, Height = 43, ForeColor = Color.Firebrick, Margin = Padding.Empty };
        enter = Theme.Button("Đăng nhập", true);
        enter.Margin = Padding.Empty;
        layout.Controls.AddRange([title, new Label { Text = "Tên đăng nhập", AutoSize = true, Margin = Padding.Empty },
            usernameBox, new Label { Text = "Mật khẩu", AutoSize = true, Margin = Padding.Empty }, passwordBox, message, enter]);
        AcceptButton = enter;
        Controls.Add(layout);
    }
}
