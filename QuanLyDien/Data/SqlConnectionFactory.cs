using Microsoft.Data.SqlClient;

namespace QuanLyDien.Data;

internal sealed class SqlConnectionFactory
{
    internal SqlConnection Create()
    {
        var connectionString = Environment.GetEnvironmentVariable("QUANLYDIEN_CONNECTION_STRING");
        var local = Path.Combine(AppContext.BaseDirectory, "connection.local.txt");
        if (string.IsNullOrWhiteSpace(connectionString) && File.Exists(local))
            connectionString = File.ReadAllText(local).Trim();

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Chưa cấu hình kết nối QuanLyDien.");

        return new SqlConnection(connectionString);
    }
}
