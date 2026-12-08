using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class MainForm
{
    private Panel content = null!;
    private FlowLayoutPanel menu = null!;
    private Label profile = null!;
    private Button logout = null!;

    private void InitializeComponent()
    {
        Text = "EVN • Quản lý điện";
        Font = new Font("Segoe UI", 10);
        BackColor = Theme.Canvas;
        ForeColor = Theme.Navy;
        ClientSize = new Size(1190, 740);
        MinimumSize = new Size(890, 600);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        var brand = new Label { Text = "EVN  |  Quản lý điện", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0), ForeColor = Color.White, Font = new Font("Segoe UI", 17, FontStyle.Bold) };
        profile = new Label { Dock = DockStyle.Right, Width = 215, TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 0, 14, 0), ForeColor = Color.White };
        logout = Theme.Button("Đăng xuất");
        logout.Dock = DockStyle.Right;
        var banner = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = Theme.Navy, Padding = new Padding(0, 0, 12, 0) };
        banner.Controls.AddRange([brand, profile, logout]);
        menu = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 51, Padding = new Padding(13, 4, 0, 0),
            BackColor = Color.White, WrapContents = false, AutoScroll = true };
        content = new Panel { Dock = DockStyle.Fill };
        Controls.AddRange([content, menu, banner]);
    }
}
