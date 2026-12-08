using System.Globalization;
using Microsoft.Data.SqlClient;
using QuanLyDien.DemoData;
using QuanLyDien.Data.Repositories;
using QuanLyDien.Features;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

internal sealed partial class FeaturePages(MainForm owner, Role role, OperationsService operations)
{
    private static string Date(DateTime value) => value.ToString("dd/MM/yyyy");
    private static string Month(DateTime value) => value.ToString("MM/yyyy");
    private static GridOption[] YearOption(DateTime value) => [new(value.Year, value.Year.ToString())];
    private static string Money(decimal value) => $"{value:N0} đ";
    private static string Counts(decimal? value) => value?.ToString("#,0.###") ?? "—";
    private static bool ParseDate(string value, out DateTime result)
        => DateTime.TryParseExact(value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    private static bool TryDecimal(string value, out decimal result)
        => decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out result);

    private bool Edit(string title, Input[] inputs, Func<string[], string?> save)
        => EditDialog.Open(owner, title, inputs, values =>
        {
            try { return save(values); }
            catch (SqlException ex) when (IsBusinessError(ex)) { return ex.Message; }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { return "Dữ liệu đã tồn tại. Kiểm tra mã hoặc kỳ ghi điện."; }
            catch (SqlException) { return "Không lưu được dữ liệu SQL Server. Hãy kiểm tra kết nối và thử lại."; }
            catch (InvalidOperationException ex) { return ex.Message; }
        });

    private static bool IsBusinessError(SqlException error) =>
        error.Number is (>= 51101 and <= 51111) or (>= 51201 and <= 51223) or (>= 51301 and <= 51309);

    private void RunBusinessAction(Action action)
    {
        try { action(); }
        catch (SqlException error) when (IsBusinessError(error)) { Notice(error.Message); }
        catch (InvalidOperationException error) { Notice(error.Message); }
    }

    private void Notice(string text) => MessageBox.Show(owner, text, "EVN", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private bool Confirm(string text) => MessageBox.Show(owner, text, "EVN", MessageBoxButtons.YesNo,
        MessageBoxIcon.Question) == DialogResult.Yes;

    private static string Status(ReadingStatus status) => status switch
    {
        ReadingStatus.New => "Chưa ghi",
        ReadingStatus.Pending => "Chờ xác nhận",
        ReadingStatus.Returned => "Trả lại",
        _ => "Đã xác nhận"
    };
}
