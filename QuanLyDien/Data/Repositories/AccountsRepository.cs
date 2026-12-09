namespace QuanLyDien.Data.Repositories;

internal sealed record UserAccount(int Id, string Login, string Name, byte RoleCode, bool Active,
    string? LatestPeriod, List<string> Routes);

partial class OperationsRepository
{
    internal List<UserAccount> Accounts()
    {
        var rows = Query("""
            WITH latest AS (
                SELECT TOP (1) ID, Thang, Nam FROM dbo.KY_GHI_DIEN ORDER BY Nam DESC, Thang DESC
            )
            SELECT u.ID, u.TenDangNhap, u.HoTen, u.VaiTro, u.HoatDong,
                FORMAT(DATEFROMPARTS(l.Nam, l.Thang, 1), 'MM/yyyy'),
                CASE WHEN t.ID IS NOT NULL THEN CONCAT(t.MaTuyen, N' · ', t.TenTuyen) END
            FROM dbo.NGUOI_DUNG u
            LEFT JOIN latest l ON u.VaiTro = 2
            LEFT JOIN dbo.PHAN_CONG_TUYEN a ON a.PeriodID = l.ID AND a.NguoiDuocGiaoID = u.ID
            LEFT JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = a.RouteID
            ORDER BY u.ID DESC, t.MaTuyen
            """, r => (Account: new UserAccount(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetByte(3),
                r.GetBoolean(4), r.IsDBNull(5) ? null : r.GetString(5), []),
                Route: r.IsDBNull(6) ? null : r.GetString(6)));
        return rows.GroupBy(r => r.Account.Id).Select(group =>
        {
            var account = group.First().Account;
            account.Routes.AddRange(group.Select(r => r.Route).OfType<string>());
            return account;
        }).ToList();
    }

    internal void CreateAccount(string login, string name, byte role, string passwordHash) => Write("""
        IF EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WITH (UPDLOCK, HOLDLOCK) WHERE TenDangNhap = @login)
            THROW 51301, N'Tên đăng nhập đã tồn tại.', 1;
        INSERT dbo.NGUOI_DUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro, HoatDong)
        VALUES (@login, @hash, @name, @role, 1);
        """, ("@login", login), ("@hash", passwordHash), ("@name", name), ("@role", role));

    internal void UpdateAccount(int manager, int id, string name, byte role, bool active) => Write("""
        DECLARE @oldRole tinyint, @oldActive bit;
        SELECT @oldRole = VaiTro, @oldActive = HoatDong FROM dbo.NGUOI_DUNG WITH (UPDLOCK, HOLDLOCK) WHERE ID = @id;
        IF @oldRole IS NULL
            THROW 51302, N'Tài khoản không còn tồn tại.', 1;
        IF @id = @manager AND (@role <> @oldRole OR @active = 0)
            THROW 51303, N'Không thể tự đổi vai trò hoặc khóa tài khoản đang đăng nhập.', 1;
        IF @oldRole IN (1,5) AND @oldActive = 1 AND (@role <> @oldRole OR @active = 0)
            AND NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WITH (UPDLOCK, HOLDLOCK)
                WHERE VaiTro IN (1,5) AND HoatDong = 1 AND ID <> @id)
            THROW 51304, N'Chi nhánh phải còn ít nhất một quản lý hoặc Admin đang hoạt động.', 1;
        IF @oldRole = 2 AND @oldActive = 1 AND (@role <> 2 OR @active = 0) AND EXISTS (
            SELECT 1 FROM dbo.PHAN_CONG_TUYEN a
            JOIN dbo.V_KY_CONG_TO v ON v.PeriodID = a.PeriodID AND v.RouteID = a.RouteID
            LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID = v.ReadingID
            WHERE a.NguoiDuocGiaoID = @id AND ISNULL(r.TrangThai, 0) <> 1)
            THROW 51305, N'Nhân viên còn tuyến chưa ghi xong. Phân công tuyến đó cho người khác trước.', 1;
        UPDATE dbo.NGUOI_DUNG SET HoTen = @name, VaiTro = @role, HoatDong = @active WHERE ID = @id;
        """, ("@manager", manager), ("@id", id), ("@name", name), ("@role", role), ("@active", active));

    internal void ResetPassword(int id, string passwordHash) => Write("""
        UPDATE dbo.NGUOI_DUNG SET MatKhauBam = @hash WHERE ID = @id;
        IF @@ROWCOUNT = 0
            THROW 51302, N'Tài khoản không còn tồn tại.', 1;
        """, ("@id", id), ("@hash", passwordHash));
}
