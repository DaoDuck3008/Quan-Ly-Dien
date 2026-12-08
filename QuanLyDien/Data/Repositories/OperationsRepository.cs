using System.Data;
using QuanLyDien.Domain;
using Microsoft.Data.SqlClient;

namespace QuanLyDien.Data.Repositories;

internal sealed record Option(int Id, string Label);
internal sealed record RouteAssignment(int RouteId, string Route, string Employee);
internal sealed record BillingPeriod(int Id, DateTime Month, DateTime Start, DateTime End, List<RouteAssignment> Assignments);
internal sealed record TariffRate(int Level, decimal From, decimal? To, decimal Price);
internal sealed record RatingPlan(int Id, string Name, TariffGroup Group, DateTime Start, DateTime? End, decimal Tax, List<TariffRate> Rates);
internal sealed record ElectricProfile(int PointId, string Name, string Address, int RouteId, string Route, string Contract,
    TariffGroup? Group, string Meter, decimal? InitialReading, string? Phone, bool Active,
    string CustomerCode = "", CustomerExtra? Extra = null);
internal sealed record CustomerExtra(string? IdNumber, string? Passport, string? BankAccount, string? Bank);

internal sealed partial class OperationsRepository(SqlConnectionFactory connections)
{
    private SqlConnection Connect()
    {
        var connection = connections.Create();
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }

    private static SqlCommand Command(SqlConnection connection, SqlTransaction? transaction, string sql,
        params (string Name, object? Value)[] args)
    {
        var cmd = new SqlCommand(sql, connection, transaction) { CommandTimeout = 8 };
        foreach (var (name, value) in args)
        {
            if (value is DateTime date)
                cmd.Parameters.Add(name, SqlDbType.Date).Value = date;
            else
                cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        return cmd;
    }

    private List<T> Query<T>(string sql, Func<SqlDataReader,T> map,
        params (string Name, object? Value)[] args)
    {
        using var connection = Connect();
        using var cmd = Command(connection, null, sql, args);
        using var reader = cmd.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read()) rows.Add(map(reader));
        return rows;
    }

    private void Write(string sql, params (string Name, object? Value)[] args)
    {
        using var connection = Connect();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        const string settings = """
            SET XACT_ABORT ON;
            SET ANSI_NULLS ON;
            SET QUOTED_IDENTIFIER ON;
            SET ANSI_PADDING ON;
            SET ANSI_WARNINGS ON;
            SET ARITHABORT ON;
            SET CONCAT_NULL_YIELDS_NULL ON;
            SET NUMERIC_ROUNDABORT OFF;
            """;
        using var cmd = Command(connection, transaction, settings + "\n" + sql, args);
        cmd.ExecuteNonQuery();
        transaction.Commit();
    }

    internal List<Option> Routes() => Query("""
        SELECT ID, CONCAT(MaTuyen, N' · ', TenTuyen) FROM dbo.TUYEN_GHI_DIEN
        WHERE HoatDong = 1 ORDER BY MaTuyen
        """, r => new Option(r.GetInt32(0), r.GetString(1)));

    internal List<Option> Readers() => Query("""
        SELECT ID, CONCAT(TenDangNhap, N' · ', HoTen) FROM dbo.NGUOI_DUNG
        WHERE VaiTro = 2 AND HoatDong = 1 ORDER BY HoTen, ID
        """, r => new Option(r.GetInt32(0), r.GetString(1)));
}
