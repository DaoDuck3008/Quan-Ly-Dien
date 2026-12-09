USE [QuanLyDien];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.CK_NGUOI_DUNG_VaiTro', N'C') IS NOT NULL
    ALTER TABLE dbo.NGUOI_DUNG DROP CONSTRAINT CK_NGUOI_DUNG_VaiTro;
ALTER TABLE dbo.NGUOI_DUNG WITH CHECK ADD CONSTRAINT CK_NGUOI_DUNG_VaiTro CHECK (VaiTro BETWEEN 1 AND 5);

-- Demo application account: admin / 123456. Existing accounts are preserved.
IF EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'admin' AND VaiTro <> 5)
    THROW 51310, N'Tên admin đã được tài khoản vai trò khác sử dụng. Chưa thay đổi tài khoản đó.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'admin')
    INSERT dbo.NGUOI_DUNG (TenDangNhap, HoTen, VaiTro, MatKhauBam, HoatDong)
    VALUES ('admin', N'Quản trị viên', 5,
        'pbkdf2-sha256$600000$Vii11xFBPOwaA+Jeu+fwnw==$UvSvXDkZIsmIEwwoVDFvweTr0EtfSXnT96fJ8jJFrvA=', 1);
COMMIT;
GO
