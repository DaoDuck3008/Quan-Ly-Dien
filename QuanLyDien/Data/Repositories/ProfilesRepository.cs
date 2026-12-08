using QuanLyDien.Domain;

namespace QuanLyDien.Data.Repositories;

partial class OperationsRepository
{
    internal List<ElectricProfile> Profiles() => Query("""
        SELECT p.ID, k.HoTen, p.DiaChi, t.ID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen),
            h.MaHopDong, h.NhomGia, c.Serial, c.ChiSoBanDau, k.DienThoai, p.HoatDong
        FROM dbo.DIEM_SU_DUNG p
        JOIN dbo.KHACH_HANG k ON k.ID = p.CustomerID
        JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = p.RouteID
        OUTER APPLY (
            SELECT TOP (1) MaHopDong, NhomGia FROM dbo.HOP_DONG
            WHERE PointID = p.ID AND NgayHieuLuc <= CAST(GETDATE() AS date)
                AND (NgayKetThuc IS NULL OR NgayKetThuc >= CAST(GETDATE() AS date))
            ORDER BY NgayHieuLuc DESC, ID DESC
        ) h
        LEFT JOIN dbo.CONG_TO c ON c.PointID = p.ID AND c.NgayThao IS NULL
        ORDER BY p.ID DESC
        """, r => new ElectricProfile(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetString(4),
            r.IsDBNull(5) ? "" : r.GetString(5), r.IsDBNull(6) ? null : TariffGroupMapping.FromCode(r.GetString(6)),
            r.IsDBNull(7) ? "" : r.GetString(7), r.IsDBNull(8) ? null : r.GetDecimal(8),
            r.IsDBNull(9) ? null : r.GetString(9), r.GetBoolean(10)));

    internal void CreateProfile(string name, string address, string? phone, int route, string contract,
        TariffGroup group, string meter, decimal initial, DateTime effective) => Write("""
        IF NOT EXISTS (SELECT 1 FROM dbo.TUYEN_GHI_DIEN WHERE ID = @route AND HoatDong = 1)
            THROW 51103, N'Tuyến đã ngừng hoạt động.', 1;
        IF EXISTS (SELECT 1 FROM dbo.HOP_DONG WITH (UPDLOCK, HOLDLOCK) WHERE MaHopDong = @contract)
            THROW 51105, N'Mã hợp đồng đã tồn tại.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CONG_TO WITH (UPDLOCK, HOLDLOCK) WHERE Serial = @meter)
            THROW 51106, N'Serial công tơ đã tồn tại.', 1;
        INSERT dbo.KHACH_HANG (HoTen, DienThoai, DiaChiLienHe) VALUES (@name, @phone, @address);
        DECLARE @customer int = SCOPE_IDENTITY();
        INSERT dbo.DIEM_SU_DUNG (CustomerID, RouteID, DiaChi) VALUES (@customer, @route, @address);
        DECLARE @point int = SCOPE_IDENTITY();
        INSERT dbo.HOP_DONG (MaHopDong, PointID, NhomGia, NgayHieuLuc) VALUES (@contract, @point, @group, @effective);
        INSERT dbo.CONG_TO (PointID, Serial, NgayLap, ChiSoBanDau) VALUES (@point, @meter, @effective, @initial);
        """, ("@name", name), ("@address", address), ("@phone", phone), ("@route", route),
            ("@contract", contract), ("@group", group.ToCode()), ("@meter", meter), ("@initial", initial), ("@effective", effective));

    internal void EditProfile(int point, string name, string address, string? phone, int route) => Write("""
        UPDATE p SET DiaChi = @address, RouteID = @route
        FROM dbo.DIEM_SU_DUNG p
        WHERE p.ID = @point AND (p.RouteID = @route OR EXISTS
            (SELECT 1 FROM dbo.TUYEN_GHI_DIEN WHERE ID = @route AND HoatDong = 1));
        IF @@ROWCOUNT = 0 THROW 51107, N'Hồ sơ hoặc tuyến ghi điện không còn phù hợp.', 1;
        UPDATE k SET HoTen = @name, DienThoai = @phone
        FROM dbo.KHACH_HANG k JOIN dbo.DIEM_SU_DUNG p ON p.CustomerID = k.ID
        WHERE p.ID = @point;
        """, ("@point", point), ("@name", name), ("@address", address), ("@phone", phone), ("@route", route));
}
