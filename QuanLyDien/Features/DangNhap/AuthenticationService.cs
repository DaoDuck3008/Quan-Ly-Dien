using System.Data;
using System.Security.Cryptography;

using QuanLyDien.Data;
using QuanLyDien.DemoData;

namespace QuanLyDien.Features.DangNhap;

internal sealed record UserSession(int Id, string FullName, Role Role);

internal sealed class AuthenticationService(SqlConnectionFactory connections)
{
    internal async Task<UserSession?> SignInAsync(string username, string password, CancellationToken cancellation)
    {
        using var connection = connections.Create();
        await connection.OpenAsync(cancellation).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT ID, HoTen, VaiTro, MatKhauBam, HoatDong
            FROM dbo.NGUOI_DUNG WHERE TenDangNhap = @username
            """;
        command.Parameters.Add("@username", SqlDbType.VarChar, 50).Value = username;
        using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellation).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellation).ConfigureAwait(false))
            return null;

        var id = reader.GetInt32(0);
        var fullName = reader.GetString(1);
        var roleCode = reader.GetByte(2);
        var hash = reader.GetString(3);
        var active = reader.GetBoolean(4);
        if (!await Task.Run(() => VerifyPassword(password, hash), cancellation).ConfigureAwait(false) || !active)
            return null;

        return roleCode switch
        {
            1 => new(id, fullName, Role.Manager),
            2 => new(id, fullName, Role.Reader),
            3 => new(id, fullName, Role.Clerk),
            4 => new(id, fullName, Role.Cashier),
            5 => new(id, fullName, Role.Admin),
            _ => null
        };
    }

    internal static string HashPassword(string password)
    {
        const int iterations = 600000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string hash)
    {
        var segments = hash.Split('$');
        if (segments.Length != 4 || segments[0] != "pbkdf2-sha256"
            || !int.TryParse(segments[1], out int iterations) || iterations is < 600000 or > 2000000)
            return false;

        Span<byte> salt = stackalloc byte[16];
        Span<byte> expected = stackalloc byte[32];
        if (!Convert.TryFromBase64String(segments[2], salt, out int saltSize) || saltSize != salt.Length
            || !Convert.TryFromBase64String(segments[3], expected, out int hashSize) || hashSize != expected.Length)
            return false;

        Span<byte> actual = stackalloc byte[32];
        Rfc2898DeriveBytes.Pbkdf2(password, salt, actual, iterations, HashAlgorithmName.SHA256);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
