namespace QuanLyDien.Forms;

partial class LoginForm
{
    private FlowLayoutPanel layout = null!;
    private Label title = null!;
    private Label usernameLabel = null!;
    private TextBox usernameBox = null!;
    private Label passwordLabel = null!;
    private TextBox passwordBox = null!;
    private Label message = null!;
    private Button enter = null!;

    private void InitializeComponent()
    {
        layout = new FlowLayoutPanel();
        title = new Label();
        usernameLabel = new Label();
        usernameBox = new TextBox();
        passwordLabel = new Label();
        passwordBox = new TextBox();
        message = new Label();
        enter = new Button();
        layout.SuspendLayout();
        SuspendLayout();

        layout.AutoSize = true;
        layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        layout.Dock = DockStyle.Top;
        layout.FlowDirection = FlowDirection.TopDown;
        layout.Padding = new Padding(30);
        layout.WrapContents = false;
        layout.Controls.Add(title);
        layout.Controls.Add(usernameLabel);
        layout.Controls.Add(usernameBox);
        layout.Controls.Add(passwordLabel);
        layout.Controls.Add(passwordBox);
        layout.Controls.Add(message);
        layout.Controls.Add(enter);

        title.AutoSize = true;
        title.Font = new Font("Segoe UI", 23F, FontStyle.Bold);
        title.Margin = new Padding(0, 0, 0, 17);
        title.Text = "EVN  |  Quản lý điện";

        usernameLabel.AutoSize = true;
        usernameLabel.Margin = new Padding(0);
        usernameLabel.Text = "Tên đăng nhập";
        usernameLabel.TabIndex = 0;

        usernameBox.AccessibleName = "Tên đăng nhập";
        usernameBox.Margin = new Padding(0, 3, 0, 12);
        usernameBox.MaxLength = 50;
        usernameBox.Size = new Size(380, 27);
        usernameBox.TabIndex = 1;

        passwordLabel.AutoSize = true;
        passwordLabel.Margin = new Padding(0);
        passwordLabel.Text = "Mật khẩu";
        passwordLabel.TabIndex = 2;

        passwordBox.AccessibleName = "Mật khẩu";
        passwordBox.Margin = new Padding(0, 3, 0, 8);
        passwordBox.MaxLength = 128;
        passwordBox.Size = new Size(380, 27);
        passwordBox.TabIndex = 3;
        passwordBox.UseSystemPasswordChar = true;

        message.ForeColor = Color.Firebrick;
        message.Margin = new Padding(0);
        message.Size = new Size(380, 43);

        enter.AutoSize = true;
        enter.BackColor = Color.FromArgb(36, 89, 197);
        enter.FlatAppearance.BorderColor = Color.FromArgb(36, 89, 197);
        enter.FlatStyle = FlatStyle.Flat;
        enter.ForeColor = Color.White;
        enter.Margin = new Padding(0);
        enter.MinimumSize = new Size(96, 36);
        enter.Padding = new Padding(10, 0, 10, 0);
        enter.TabIndex = 4;
        enter.Text = "Đăng nhập";
        enter.UseVisualStyleBackColor = false;

        AcceptButton = enter;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.FromArgb(243, 247, 253);
        ClientSize = new Size(448, 337);
        Controls.Add(layout);
        Font = new Font("Segoe UI", 11F);
        ForeColor = Color.FromArgb(20, 43, 75);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimumSize = new Size(464, 376);
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "EVN • Đăng nhập";

        layout.ResumeLayout(false);
        layout.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }
}
