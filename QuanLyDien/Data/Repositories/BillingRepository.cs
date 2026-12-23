namespace QuanLyDien.Data.Repositories;

partial class OperationsRepository
{
    internal List<MeterReading> Readings(int? readerId) => Query("""
        SELECT r.ID, v.PeriodID, v.MeterID, v.Nam, v.Thang, v.RouteID, v.Tuyen, v.Serial, v.HoTen, v.DiaChi,
            COALESCE(r.ChiSoDauKy, previous.ChiSoCuoiKy, v.ChiSoBanDau), r.ChiSoCuoiKy,
            r.TrangThai, r.GhiChu, r.LyDoTraLai, r.NgayGhi, u.HoTen
        FROM dbo.V_KY_CONG_TO v
        LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID = v.ReadingID
        LEFT JOIN dbo.NGUOI_DUNG u ON u.ID = r.NguoiGhiID
        OUTER APPLY (
            SELECT TOP (1) old.ChiSoCuoiKy
            FROM dbo.CHI_SO_CONG_TO old JOIN dbo.KY_GHI_DIEN p ON p.ID = old.PeriodID
            WHERE old.MeterID = v.MeterID AND p.NgayKetThucGhi < v.NgayKetThucGhi AND old.TrangThai = 1
            ORDER BY p.NgayKetThucGhi DESC
        ) previous
        WHERE @reader IS NULL OR EXISTS (SELECT 1 FROM dbo.PHAN_CONG_TUYEN a
            WHERE a.PeriodID = v.PeriodID AND a.RouteID = v.RouteID AND a.NguoiDuocGiaoID = @reader)
        ORDER BY v.Nam DESC, v.Thang DESC, r.NgayGhi DESC, r.ID DESC, v.Tuyen, v.Serial
        """, r => new MeterReading(r.IsDBNull(0) ? null : r.GetInt32(0), r.GetInt32(1), r.GetInt32(2),
            new(r.GetInt16(3), r.GetByte(4), 1), new(r.GetInt32(5), r.GetString(6)),
            r.GetString(7), r.GetString(8), r.GetString(9), r.GetDecimal(10), r.IsDBNull(11) ? null : r.GetDecimal(11),
            r.IsDBNull(12) ? ReadingStatus.New : (ReadingStatus)r.GetByte(12), r.IsDBNull(13) ? null : r.GetString(13),
            r.IsDBNull(14) ? null : r.GetString(14), r.IsDBNull(15) ? null : r.GetDateTime(15),
            r.IsDBNull(16) ? null : r.GetString(16)), ("@reader", readerId));

    internal void RecordReading(int user, MeterReading row, decimal end, string note) => Write("""
        EXEC dbo.QLD_GhiChiSo @user, @period, @meter, @reading, @end, @note
        """, ("@user", user), ("@period", row.PeriodId), ("@meter", row.MeterId), ("@reading", row.Id),
        ("@end", end), ("@note", note));

    internal void ReviewReading(int user, int reading, decimal end, bool approve, string? reason) => Write("""
        EXEC dbo.QLD_XuLyChiSo @user, @reading, @end, @approve, @reason
        """, ("@user", user), ("@reading", reading), ("@end", end), ("@approve", approve), ("@reason", reason));

    internal List<BillingInvoice> Invoices()
    {
        var rows = Query("""
            SELECT i.ID, p.Nam, p.Thang, k.HoTen, h.MaHopDong, v.TenBieuGia, i.NgayLap, r.ChiSoCuoiKy,
                i.ThueSuatApDung, i.TienTruocThue, i.TienThue, i.TongTien, COALESCE(paid.Total, 0),
                CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH a WHERE a.InvoiceID = i.ID AND a.TrangThai = 0)
                    THEN 1 ELSE 0 END AS bit), child.Bac, child.SanLuong, child.DonGiaApDung, child.ThanhTien,
                child.NgayThu, child.SoTien, child.HinhThuc
            FROM dbo.HOA_DON i
            JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
            JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
            JOIN dbo.KHACH_HANG k ON k.ID = d.CustomerID
            JOIN dbo.HOP_DONG h ON h.ID = i.ContractID
            JOIN dbo.PHIEN_BAN_GIA v ON v.ID = i.TariffID
            JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
            OUTER APPLY (SELECT SUM(SoTien) AS Total FROM dbo.GIAO_DICH_THU WHERE InvoiceID = i.ID) paid
            OUTER APPLY (
                SELECT g.Bac, c.SanLuong, c.DonGiaApDung, c.ThanhTien, CAST(NULL AS datetime2) AS NgayThu,
                    CAST(NULL AS decimal(18,0)) AS SoTien, CAST(NULL AS nvarchar(30)) AS HinhThuc, c.ID
                FROM dbo.CHI_TIET_HOA_DON c JOIN dbo.MUC_GIA g ON g.ID = c.TariffLineID WHERE c.InvoiceID = i.ID
                UNION ALL
                SELECT NULL, NULL, NULL, NULL, t.NgayThu, t.SoTien, t.HinhThuc, t.ID
                FROM dbo.GIAO_DICH_THU t WHERE t.InvoiceID = i.ID
            ) child
            ORDER BY i.NgayLap DESC, i.ID DESC, child.Bac, child.NgayThu, child.ID
            """, r =>
        {
            var invoice = new BillingInvoice(r.GetInt32(0), new(r.GetInt16(1), r.GetByte(2), 1), r.GetString(3),
                r.GetString(4), r.GetString(5), r.GetDateTime(6), r.GetDecimal(7), r.GetDecimal(8), r.GetDecimal(9),
                r.GetDecimal(10), r.GetDecimal(11), r.GetDecimal(12), r.GetBoolean(13), [], []);
            InvoiceLine? line = r.IsDBNull(14) ? null : new(r.GetByte(14), r.GetDecimal(15), r.GetDecimal(16), r.GetDecimal(17));
            InvoicePayment? payment = r.IsDBNull(18) ? null : new(r.GetDateTime(18), r.GetDecimal(19), r.IsDBNull(20) ? null : r.GetString(20));
            return (invoice, line, payment);
        });
        return rows.GroupBy(row => row.invoice.Id).Select(group =>
        {
            var invoice = group.First().invoice;
            invoice.Lines.AddRange(group.Select(row => row.line).OfType<InvoiceLine>());
            invoice.Payments.AddRange(group.Select(row => row.payment).OfType<InvoicePayment>());
            return invoice;
        }).ToList();
    }

    internal void TakePayment(int user, int invoice, decimal amount, string method) => Write("""
        EXEC dbo.QLD_ThuTien @user, @invoice, @amount, @method
        """, ("@user", user), ("@invoice", invoice), ("@amount", amount), ("@method", method));

    internal List<AdjustmentRequest> Adjustments() => Query("""
        SELECT a.ID, i.ID, k.HoTen, p.Nam, p.Thang, c.Serial, a.ChiSoCu, a.ChiSoDeNghi, a.LyDo,
            a.TrangThai, a.LyDoTuChoi, a.ThoiDiemYeuCau, requester.HoTen, reviewer.HoTen
        FROM dbo.YEU_CAU_DIEU_CHINH a
        JOIN dbo.HOA_DON i ON i.ID = a.InvoiceID
        JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
        JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
        JOIN dbo.CONG_TO c ON c.ID = r.MeterID
        JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
        JOIN dbo.KHACH_HANG k ON k.ID = d.CustomerID
        JOIN dbo.NGUOI_DUNG requester ON requester.ID = a.NguoiYeuCauID
        LEFT JOIN dbo.NGUOI_DUNG reviewer ON reviewer.ID = a.NguoiDuyetID
        ORDER BY a.ThoiDiemYeuCau DESC, a.ID DESC
        """, r => new AdjustmentRequest(r.GetInt32(0), r.GetInt32(1), r.GetString(2),
            new(r.GetInt16(3), r.GetByte(4), 1), r.GetString(5), r.GetDecimal(6), r.GetDecimal(7),
            r.GetString(8), (AdjustmentStatus)r.GetByte(9), r.IsDBNull(10) ? null : r.GetString(10),
            r.GetDateTime(11), r.GetString(12), r.IsDBNull(13) ? null : r.GetString(13)));

    internal void RequestAdjustment(int user, BillingInvoice invoice, decimal proposed, string reason) => Write("""
        EXEC dbo.QLD_YeuCauDieuChinh @user, @invoice, @original, @proposed, @reason
        """, ("@user", user), ("@invoice", invoice.Id), ("@original", invoice.EndReading), ("@proposed", proposed), ("@reason", reason));

    internal void ReviewAdjustment(int user, AdjustmentRequest request, bool approve, string? reason) => Write("""
        EXEC dbo.QLD_DuyetDieuChinh @user, @request, @invoice, @approve, @reason
        """, ("@user", user), ("@request", request.Id), ("@invoice", request.InvoiceId), ("@approve", approve), ("@reason", reason));

    internal List<RevenuePeriod> Revenue() => Query("""
        WITH bills AS (
            SELECT i.PeriodID, COUNT(*) AS Total, SUM(r.ChiSoCuoiKy - r.ChiSoDauKy) AS Usage,
                SUM(i.TienTruocThue) AS Subtotal, SUM(i.TienThue) AS Tax, SUM(i.TongTien) AS Amount
            FROM dbo.HOA_DON i JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID GROUP BY i.PeriodID
        ), receipts AS (
            SELECT i.PeriodID, SUM(t.SoTien) AS Amount,
                SUM(CASE WHEN t.HinhThuc = N'Tiền mặt' THEN t.SoTien ELSE 0 END) AS Cash,
                SUM(CASE WHEN t.HinhThuc = N'Chuyển khoản' THEN t.SoTien ELSE 0 END) AS Transfer
            FROM dbo.GIAO_DICH_THU t JOIN dbo.HOA_DON i ON i.ID = t.InvoiceID GROUP BY i.PeriodID
        )
        SELECT p.Nam, p.Thang, b.Total, b.Usage, b.Subtotal, b.Tax, b.Amount,
            COALESCE(t.Amount, 0), COALESCE(t.Cash, 0), COALESCE(t.Transfer, 0)
        FROM dbo.KY_GHI_DIEN p
        JOIN bills b ON b.PeriodID = p.ID
        LEFT JOIN receipts t ON t.PeriodID = p.ID
        ORDER BY p.Nam DESC, p.Thang DESC
        """, r => new RevenuePeriod(new(r.GetInt16(0), r.GetByte(1), 1), r.GetInt32(2), r.GetDecimal(3),
            r.GetDecimal(4), r.GetDecimal(5), r.GetDecimal(6), r.GetDecimal(7), r.GetDecimal(8), r.GetDecimal(9)));

    internal List<RevenueTier> RevenueByTier() => Query("""
        SELECT p.Nam, p.Thang, g.Bac, SUM(c.SanLuong), SUM(c.ThanhTien)
        FROM dbo.CHI_TIET_HOA_DON c
        JOIN dbo.MUC_GIA g ON g.ID = c.TariffLineID
        JOIN dbo.HOA_DON i ON i.ID = c.InvoiceID
        JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
        GROUP BY p.Nam, p.Thang, g.Bac
        ORDER BY p.Nam DESC, p.Thang DESC, g.Bac
        """, r => new RevenueTier(new(r.GetInt16(0), r.GetByte(1), 1), r.GetByte(2), r.GetDecimal(3),
            r.GetDecimal(4)));

    internal List<RevenueRoute> RevenueByRoute() => Query("""
        SELECT p.Nam, p.Thang, CONCAT(t.MaTuyen, N' · ', t.TenTuyen), COUNT(*), SUM(i.TienTruocThue)
        FROM dbo.HOA_DON i
        JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
        JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
        JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = d.RouteID
        GROUP BY p.Nam, p.Thang, t.MaTuyen, t.TenTuyen
        ORDER BY p.Nam DESC, p.Thang DESC, t.MaTuyen
        """, r => new RevenueRoute(new(r.GetInt16(0), r.GetByte(1), 1), r.GetString(2), r.GetInt32(3),
            r.GetDecimal(4)));

    internal List<PeriodReport> Reports() => Query("""
        WITH meters AS (
            SELECT PeriodID, COUNT(*) AS Total, COUNT(ReadingID) AS Recorded FROM dbo.V_KY_CONG_TO GROUP BY PeriodID
        ), bills AS (
            SELECT i.PeriodID, COUNT(*) AS Total, SUM(r.ChiSoCuoiKy - r.ChiSoDauKy) AS Usage,
                SUM(i.TongTien) AS Amount
            FROM dbo.HOA_DON i JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID GROUP BY i.PeriodID
        ), receipts AS (
            SELECT i.PeriodID, SUM(t.SoTien) AS Amount
            FROM dbo.GIAO_DICH_THU t JOIN dbo.HOA_DON i ON i.ID = t.InvoiceID GROUP BY i.PeriodID
        )
        SELECT p.Nam, p.Thang, p.NgayBatDauGhi, p.NgayKetThucGhi, COALESCE(m.Recorded, 0), COALESCE(m.Total, 0),
            COALESCE(b.Total, 0), COALESCE(b.Usage, 0), COALESCE(b.Amount, 0), COALESCE(t.Amount, 0)
        FROM dbo.KY_GHI_DIEN p
        LEFT JOIN meters m ON m.PeriodID = p.ID
        LEFT JOIN bills b ON b.PeriodID = p.ID
        LEFT JOIN receipts t ON t.PeriodID = p.ID
        ORDER BY p.Nam DESC, p.Thang DESC
        """, r => new PeriodReport(new(r.GetInt16(0), r.GetByte(1), 1), r.GetDateTime(2), r.GetDateTime(3),
            r.GetInt32(4), r.GetInt32(5), r.GetInt32(6), r.GetDecimal(7), r.GetDecimal(8), r.GetDecimal(9)));
    internal List<RouteReport> RouteReports() => Query("""
        WITH meters AS (
            SELECT PeriodID, RouteID, MIN(Tuyen) AS Route, COUNT(*) AS Total, COUNT(ReadingID) AS Recorded
            FROM dbo.V_KY_CONG_TO GROUP BY PeriodID, RouteID
        ), bills AS (
            SELECT i.PeriodID, d.RouteID, COUNT(*) AS Total, SUM(r.ChiSoCuoiKy - r.ChiSoDauKy) AS Usage,
                SUM(i.TongTien) AS Amount
            FROM dbo.HOA_DON i
            JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
            JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
            GROUP BY i.PeriodID, d.RouteID
        ), receipts AS (
            SELECT i.PeriodID, d.RouteID, SUM(t.SoTien) AS Amount
            FROM dbo.GIAO_DICH_THU t
            JOIN dbo.HOA_DON i ON i.ID = t.InvoiceID
            JOIN dbo.DIEM_SU_DUNG d ON d.ID = i.PointID
            GROUP BY i.PeriodID, d.RouteID
        )
        SELECT p.Nam, p.Thang, m.Route, m.Recorded, m.Total, COALESCE(b.Total, 0), COALESCE(b.Usage, 0),
            COALESCE(b.Amount, 0), COALESCE(t.Amount, 0)
        FROM dbo.KY_GHI_DIEN p
        JOIN meters m ON m.PeriodID = p.ID
        LEFT JOIN bills b ON b.PeriodID = p.ID AND b.RouteID = m.RouteID
        LEFT JOIN receipts t ON t.PeriodID = p.ID AND t.RouteID = m.RouteID
        ORDER BY p.Nam DESC, p.Thang DESC, m.Route
        """, r => new RouteReport(new(r.GetInt16(0), r.GetByte(1), 1), r.GetString(2), r.GetInt32(3), r.GetInt32(4),
            r.GetInt32(5), r.GetDecimal(6), r.GetDecimal(7), r.GetDecimal(8)));
}
