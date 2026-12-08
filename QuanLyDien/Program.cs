using System.Globalization;
using QuanLyDien.Data;
using QuanLyDien.Data.Repositories;
using QuanLyDien.Features;
using QuanLyDien.Features.DangNhap;
using QuanLyDien.Forms;

namespace QuanLyDien;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        ApplicationConfiguration.Initialize();
        var connections = new SqlConnectionFactory();
        var auth = new AuthenticationService(connections);
        var repository = new OperationsRepository(connections);
        while (true)
        {
            using var login = new LoginForm(auth);
            if (login.ShowDialog() != DialogResult.OK || login.Session is not { } session)
                return;
            using var main = new MainForm(session, new OperationsService(repository, session));
            main.ShowDialog();
            if (!main.LoggedOut) return;
        }
    }
}
