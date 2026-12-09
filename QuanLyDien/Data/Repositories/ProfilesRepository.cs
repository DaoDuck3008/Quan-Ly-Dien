using QuanLyDien.Domain;

namespace QuanLyDien.Data.Repositories;

internal sealed record MeterProfile(int Id, string Code, string Customer, string Address, Option Route,
    DateTime Installed, DateTime? Removed, decimal InitialReading);

internal sealed record ContractProfile(int Id, string Code, string Customer, string Address, Option Route,
    DateTime Effective, DateTime? End, TariffGroup Group);

partial class OperationsRepository
{
    internal List<MeterProfile> Meters() => Query("""
        SELECT c.ID, c.Serial, k.HoTen, p.DiaChi, t.ID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen),
            c.NgayLap, c.NgayThao, c.ChiSoBanDau
        FROM dbo.CONG_TO c
        JOIN dbo.DIEM_SU_DUNG p ON p.ID = c.PointID
        JOIN dbo.KHACH_HANG k ON k.ID = p.CustomerID
        JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = p.RouteID
        ORDER BY c.NgayLap DESC, c.ID DESC
        """, r => new MeterProfile(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
            new(r.GetInt32(4), r.GetString(5)), r.GetDateTime(6),
            r.IsDBNull(7) ? null : r.GetDateTime(7), r.GetDecimal(8)));

    internal List<ContractProfile> Contracts() => Query("""
        SELECT h.ID, h.MaHopDong, k.HoTen, p.DiaChi, t.ID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen),
            h.NgayHieuLuc, h.NgayKetThuc, h.NhomGia
        FROM dbo.HOP_DONG h
        JOIN dbo.DIEM_SU_DUNG p ON p.ID = h.PointID
        JOIN dbo.KHACH_HANG k ON k.ID = p.CustomerID
        JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = p.RouteID
        ORDER BY h.NgayHieuLuc DESC, h.ID DESC
        """, r => new ContractProfile(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
            new(r.GetInt32(4), r.GetString(5)), r.GetDateTime(6),
            r.IsDBNull(7) ? null : r.GetDateTime(7), TariffGroupMapping.FromCode(r.GetString(8))));

    internal List<ElectricProfile> Profiles() => Query("""
        SELECT p.ID, k.HoTen, p.DiaChi, t.ID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen),
            h.MaHopDong, h.NhomGia, c.Serial, c.ChiSoBanDau, k.DienThoai, p.HoatDong,
            k.MaKhachHang, k.SoDinhDanh, k.SoHoChieu, k.SoTaiKhoan, k.NganHang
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
            r.IsDBNull(9) ? null : r.GetString(9), r.GetBoolean(10), r.GetString(11),
            new(Text(r, 12), Text(r, 13), Text(r, 14), Text(r, 15))));

    internal void CreateProfile(string name, string address, string? phone, int route, string contract,
        TariffGroup group, string meter, decimal initial, DateTime effective, CustomerExtra extra) => Write("""
        IF NOT EXISTS (SELECT 1 FROM dbo.TUYEN_GHI_DIEN WHERE ID = @route AND HoatDong = 1)
            THROW 51103, N'Tuyến đã ngừng hoạt động.', 1;
        IF EXISTS (SELECT 1 FROM dbo.HOP_DONG WITH (UPDLOCK, HOLDLOCK) WHERE MaHopDong = @contract)
            THROW 51105, N'Mã hợp đồng đã tồn tại.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CONG_TO WITH (UPDLOCK, HOLDLOCK) WHERE Serial = @meter)
            THROW 51106, N'Serial công tơ đã tồn tại.', 1;
        INSERT dbo.KHACH_HANG (HoTen, DienThoai, DiaChiLienHe, SoDinhDanh, MaSoThue, SoHoChieu, SoTaiKhoan, NganHang)
        VALUES (@name, @phone, @address, @idNumber, @idNumber, @passport, @account, @bank);
        DECLARE @customer int = SCOPE_IDENTITY();
        INSERT dbo.DIEM_SU_DUNG (CustomerID, RouteID, DiaChi) VALUES (@customer, @route, @address);
        DECLARE @point int = SCOPE_IDENTITY();
        INSERT dbo.HOP_DONG (MaHopDong, PointID, NhomGia, NgayHieuLuc) VALUES (@contract, @point, @group, @effective);
        INSERT dbo.CONG_TO (PointID, Serial, NgayLap, ChiSoBanDau) VALUES (@point, @meter, @effective, @initial);
        """, ("@name", name), ("@address", address), ("@phone", phone), ("@route", route),
            ("@contract", contract), ("@group", group.ToCode()), ("@meter", meter), ("@initial", initial), ("@effective", effective),
            ("@idNumber", extra.IdNumber), ("@passport", extra.Passport), ("@account", extra.BankAccount), ("@bank", extra.Bank));

    internal void EditProfile(int point, string name, string address, string? phone, int route, CustomerExtra? extra) => Write("""
        UPDATE p SET DiaChi = @address, RouteID = @route
        FROM dbo.DIEM_SU_DUNG p
        WHERE p.ID = @point AND (p.RouteID = @route OR EXISTS
            (SELECT 1 FROM dbo.TUYEN_GHI_DIEN WHERE ID = @route AND HoatDong = 1));
        IF @@ROWCOUNT = 0 THROW 51107, N'Hồ sơ hoặc tuyến ghi điện không còn phù hợp.', 1;
        UPDATE k SET HoTen = @name, DienThoai = @phone
        FROM dbo.KHACH_HANG k JOIN dbo.DIEM_SU_DUNG p ON p.CustomerID = k.ID
        WHERE p.ID = @point;
        IF @hasExtra = 1
            UPDATE k SET SoDinhDanh = @idNumber, MaSoThue = @idNumber, SoHoChieu = @passport,
                SoTaiKhoan = @account, NganHang = @bank
            FROM dbo.KHACH_HANG k JOIN dbo.DIEM_SU_DUNG p ON p.CustomerID = k.ID
            WHERE p.ID = @point;
        """, ("@point", point), ("@name", name), ("@address", address), ("@phone", phone), ("@route", route),
            ("@hasExtra", extra is not null), ("@idNumber", extra?.IdNumber), ("@passport", extra?.Passport),
            ("@account", extra?.BankAccount), ("@bank", extra?.Bank));

    internal void StopPoint(int point) => Write("""
        IF NOT EXISTS (SELECT 1 FROM dbo.DIEM_SU_DUNG WITH (UPDLOCK, HOLDLOCK) WHERE ID = @point AND HoatDong = 1)
            THROW 51306, N'Điểm sử dụng đã ngừng hoạt động hoặc không còn tồn tại.', 1;
        IF EXISTS (
            SELECT 1 FROM dbo.V_KY_CONG_TO v
            LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID = v.ReadingID
            WHERE v.PointID = @point AND ISNULL(r.TrangThai, 0) <> 1)
            THROW 51307, N'Điểm còn chỉ số chưa ghi hoặc chưa xác nhận. Ghi và xác nhận chỉ số cuối trước khi ngừng.', 1;
        IF EXISTS (
            SELECT 1 FROM dbo.HOA_DON i
            WHERE i.PointID = @point
              AND i.TongTien > ISNULL((SELECT SUM(g.SoTien) FROM dbo.GIAO_DICH_THU g WHERE g.InvoiceID = i.ID), 0))
            THROW 51308, N'Khách hàng còn hóa đơn chưa thu đủ. Thu hết tiền trước khi ngừng cấp điện.', 1;
        IF EXISTS (
            SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH y JOIN dbo.HOA_DON i ON i.ID = y.InvoiceID
            WHERE i.PointID = @point AND y.TrangThai = 0)
            THROW 51309, N'Điểm còn yêu cầu điều chỉnh đang chờ duyệt.', 1;
        UPDATE dbo.DIEM_SU_DUNG SET HoatDong = 0 WHERE ID = @point;
        """, ("@point", point));

    internal void ResumePoint(int point) => Write("""
        IF NOT EXISTS (SELECT 1 FROM dbo.DIEM_SU_DUNG WITH (UPDLOCK, HOLDLOCK) WHERE ID = @point AND HoatDong = 0)
            THROW 51306, N'Điểm sử dụng đang hoạt động hoặc không còn tồn tại.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.DIEM_SU_DUNG p JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = p.RouteID
            WHERE p.ID = @point AND t.HoatDong = 1)
            THROW 51306, N'Tuyến của điểm này đã ngừng. Chuyển điểm sang tuyến khác trước khi mở lại.', 1;
        UPDATE dbo.DIEM_SU_DUNG SET HoatDong = 1 WHERE ID = @point;
        """, ("@point", point));
}
