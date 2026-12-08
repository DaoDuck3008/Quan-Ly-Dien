using System.Data.Common;
using QuanLyDien.Features.DangNhap;

namespace QuanLyDien.Forms;

internal sealed partial class LoginForm : Form
{
    internal UserSession? Session { get; private set; }

    public LoginForm() => InitializeComponent();

    internal LoginForm(AuthenticationService authentication) : this()
    {
        enter.Click += async (_, _) =>
        {
            var username = usernameBox.Text.Trim();
            if (username.Length == 0 || passwordBox.TextLength == 0)
            {
                message.Text = "Nhập tên đăng nhập và mật khẩu.";
                return;
            }

            enter.Enabled = false;
            message.Text = "Đang đăng nhập…";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            try
            {
                Session = await authentication.SignInAsync(username, passwordBox.Text, timeout.Token);
                if (IsDisposed) return;
                if (Session is not null)
                    DialogResult = DialogResult.OK;
                else
                {
                    message.Text = "Tên đăng nhập hoặc mật khẩu không hợp lệ.";
                    passwordBox.SelectAll();
                    passwordBox.Focus();
                }
            }
            catch (InvalidOperationException)
            {
                if (!IsDisposed) message.Text = "Kiểm tra cấu hình kết nối QuanLyDien.";
            }
            catch (Exception ex) when (ex is DbException or OperationCanceledException or IOException or ArgumentException)
            {
                if (!IsDisposed) message.Text = "Không kết nối được SQL Server. Kiểm tra máy chủ và cấu hình.";
            }
            finally
            {
                if (!IsDisposed) enter.Enabled = true;
            }
        };
    }
}
