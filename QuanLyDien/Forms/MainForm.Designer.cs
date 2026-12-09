namespace QuanLyDien.Forms;

partial class MainForm
{
    private Panel content = null!;
    private FlowLayoutPanel menu = null!;
    private Panel banner = null!;
    private Label brand = null!;
    private Label profile = null!;
    private Button logout = null!;

    private void InitializeComponent()
    {
        content = new Panel();
        menu = new FlowLayoutPanel();
        banner = new Panel();
        brand = new Label();
        profile = new Label();
        logout = new Button();
        banner.SuspendLayout();
        SuspendLayout();

        content.Dock = DockStyle.Fill;

        menu.AutoScroll = true;
        menu.BackColor = Color.White;
        menu.Dock = DockStyle.Top;
        menu.Padding = new Padding(13, 4, 0, 0);
        menu.Size = new Size(1190, 64);
        menu.WrapContents = false;

        banner.BackColor = Color.FromArgb(20, 43, 75);
        banner.Controls.Add(brand);
        banner.Controls.Add(profile);
        banner.Controls.Add(logout);
        banner.Dock = DockStyle.Top;
        banner.Padding = new Padding(0, 0, 12, 0);
        banner.Size = new Size(1190, 55);

        brand.Dock = DockStyle.Fill;
        brand.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        brand.ForeColor = Color.White;
        brand.Padding = new Padding(16, 0, 0, 0);
        brand.Text = "EVN  |  Quản lý điện";
        brand.TextAlign = ContentAlignment.MiddleLeft;

        profile.Dock = DockStyle.Right;
        profile.ForeColor = Color.White;
        profile.Padding = new Padding(0, 0, 14, 0);
        profile.Size = new Size(215, 55);
        profile.TextAlign = ContentAlignment.MiddleRight;

        logout.AutoSize = true;
        logout.BackColor = Color.White;
        logout.Dock = DockStyle.Right;
        logout.FlatAppearance.BorderColor = Color.FromArgb(208, 221, 238);
        logout.FlatStyle = FlatStyle.Flat;
        logout.ForeColor = Color.FromArgb(20, 43, 75);
        logout.MinimumSize = new Size(96, 36);
        logout.Padding = new Padding(10, 0, 10, 0);
        logout.Text = "Đăng xuất";
        logout.UseVisualStyleBackColor = false;

        BackColor = Color.FromArgb(243, 247, 253);
        ClientSize = new Size(1190, 740);
        Controls.Add(content);
        Controls.Add(menu);
        Controls.Add(banner);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(20, 43, 75);
        MinimumSize = new Size(890, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "EVN • Quản lý điện";
        WindowState = FormWindowState.Maximized;

        banner.ResumeLayout(false);
        banner.PerformLayout();
        ResumeLayout(false);
    }
}
