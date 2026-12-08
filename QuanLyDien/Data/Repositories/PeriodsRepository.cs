namespace QuanLyDien.Data.Repositories;

partial class OperationsRepository
{
    internal List<BillingPeriod> Periods()
    {
        var rows = Query("""
            SELECT p.ID, p.Nam, p.Thang, p.NgayBatDauGhi, p.NgayKetThucGhi,
              t.ID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen), u.HoTen
            FROM dbo.KY_GHI_DIEN p
            LEFT JOIN dbo.PHAN_CONG_TUYEN a ON a.PeriodID = p.ID
            LEFT JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = a.RouteID
            LEFT JOIN dbo.NGUOI_DUNG u ON u.ID = a.NguoiDuocGiaoID
            ORDER BY p.Nam DESC, p.Thang DESC, t.MaTuyen
            """, r => (Period: new BillingPeriod(r.GetInt32(0), new DateTime(r.GetInt16(1), r.GetByte(2), 1),
                r.GetDateTime(3), r.GetDateTime(4), []), Assignment: r.IsDBNull(5) ? null : new RouteAssignment(r.GetInt32(5), r.GetString(6), r.GetString(7))));
        return rows.GroupBy(r => r.Period.Id).Select(group =>
        {
            var period = group.First().Period;
            period.Assignments.AddRange(group.Select(r => r.Assignment).OfType<RouteAssignment>());
            return period;
        }).ToList();
    }

    internal void SavePeriod(DateTime start, DateTime end) => Write("""
        IF EXISTS (SELECT 1 FROM dbo.KY_GHI_DIEN WITH (UPDLOCK, HOLDLOCK) WHERE Nam = @year AND Thang = @month)
            THROW 51101, N'Kỳ ghi điện này đã tồn tại.', 1;
        IF EXISTS (SELECT 1 FROM dbo.KY_GHI_DIEN WITH (UPDLOCK, HOLDLOCK)
            WHERE NgayBatDauGhi <= @end AND NgayKetThucGhi >= @start)
            THROW 51102, N'Khoảng ngày trùng kỳ ghi điện hiện có.', 1;
        INSERT dbo.KY_GHI_DIEN (Thang, Nam, NgayBatDauGhi, NgayKetThucGhi) VALUES (@month, @year, @start, @end);
        """, ("@month", start.Month), ("@year", start.Year), ("@start", start), ("@end", end));

    internal void Assign(int period, int route, int employee) => Write("""
        IF NOT EXISTS (SELECT 1 FROM dbo.TUYEN_GHI_DIEN WHERE ID = @route AND HoatDong = 1)
            THROW 51103, N'Tuyến đã ngừng hoạt động.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE ID = @employee AND VaiTro = 2 AND HoatDong = 1)
            THROW 51104, N'Nhân viên ghi điện không còn hoạt động.', 1;
        UPDATE dbo.PHAN_CONG_TUYEN WITH (UPDLOCK, HOLDLOCK)
        SET NguoiDuocGiaoID = @employee WHERE PeriodID = @period AND RouteID = @route;
        IF @@ROWCOUNT = 0
            INSERT dbo.PHAN_CONG_TUYEN (PeriodID, RouteID, NguoiDuocGiaoID) VALUES (@period, @route, @employee);
        """, ("@period", period), ("@route", route), ("@employee", employee));
}
