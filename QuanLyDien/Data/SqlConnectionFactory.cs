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
        {
            int port = int.TryParse(Environment.GetEnvironmentVariable("QUANLYDIEN_SQL_PORT"), out int configuredPort)
                && configuredPort is >= 1 and <= 65535 ? configuredPort : 14333;

            connectionString = new SqlConnectionStringBuilder
            {
                DataSource = $"tcp:127.0.0.1,{port}",
                InitialCatalog = "QuanLyDien",
                UserID = "quanlydien_app",
                Password = "123456",
                Encrypt = true,
                TrustServerCertificate = true,
                ConnectTimeout = 5
            }.ConnectionString;
        }

        return new SqlConnection(connectionString);
    }
}
