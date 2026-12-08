namespace QuanLyDien.Data.Repositories;

internal sealed record InvoicePrintInfo(string CustomerCode, string Address, string? Phone, DateTime PeriodStart,
    DateTime PeriodEnd, string Serial, string? IdNumber, string? TaxCode, string? Passport, string? CompanyName,
    string? BudgetCode, string? BankAccount, string? Bank, string PaymentMethods);

internal sealed record SellerInfo(string Name, string TaxCode, string Address, string Phone, string BankAccount,
    string Bank, string SerialSuffix);

partial class OperationsRepository
{
    internal InvoicePrintInfo? InvoicePrintInfo(int invoice) => Query("""
        SELECT k.MaKhachHang, d.DiaChi, k.DienThoai, p.NgayBatDauGhi, p.NgayKetThucGhi, c.Serial,
            k.SoDinhDanh, k.MaSoThue, k.SoHoChieu, k.TenDonVi, k.MaDonViQHNS, k.SoTaiKhoan, k.NganHang,
            CASE
                WHEN pay.Cash = 1 AND pay.Transfer = 1 THEN 'TM/CK'
                WHEN pay.Transfer = 1 THEN 'CK'
                WHEN pay.Cash = 1 THEN 'TM'
                ELSE 'TM/CK' END
        FROM dbo.HOA_DON i
        JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
        JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
        JOIN dbo.KHACH_HANG k ON k.ID = d.CustomerID
        JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
        JOIN dbo.CONG_TO c ON c.ID = r.MeterID
        CROSS APPLY (SELECT
            MAX(CASE WHEN g.HinhThuc = N'Chuyển khoản' THEN 1 ELSE 0 END) AS Transfer,
            MAX(CASE WHEN g.HinhThuc = N'Chuyển khoản' THEN 0 ELSE 1 END) AS Cash
            FROM dbo.GIAO_DICH_THU g WHERE g.InvoiceID = i.ID) pay
        WHERE i.ID = @invoice
        """, r => new InvoicePrintInfo(r.GetString(0), r.GetString(1), Text(r, 2), r.GetDateTime(3), r.GetDateTime(4),
            r.GetString(5), Text(r, 6), Text(r, 7), Text(r, 8), Text(r, 9), Text(r, 10), Text(r, 11), Text(r, 12),
            r.GetString(13)), ("@invoice", invoice)).SingleOrDefault();

    internal SellerInfo Seller() => Query("""
        SELECT TenDonVi, MaSoThue, DiaChi, DienThoai, SoTaiKhoan, NganHang, KyHieuHoaDon
        FROM dbo.THONG_TIN_DON_VI WHERE ID = 1
        """, r => new SellerInfo(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4),
            r.GetString(5), r.GetString(6))).SingleOrDefault()
        ?? throw new InvalidOperationException("Chưa có thông tin công ty điện lực. Chạy script phase5-invoice-info.sql.");

    private static string? Text(Microsoft.Data.SqlClient.SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
}
