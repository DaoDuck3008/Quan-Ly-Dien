USE [QuanLyDien];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF USER_ID(N'quanlydien_app') IS NULL
    THROW 51030, N'Tạo tài khoản SQL của ứng dụng trước khi cấp quyền Phase 4.', 1;

-- Quản lý chi nhánh tạo tài khoản, đổi vai trò, khóa tài khoản và đặt lại mật khẩu.
-- Tên đăng nhập không được sửa sau khi tạo.
GRANT INSERT ON dbo.NGUOI_DUNG TO [quanlydien_app];
GRANT UPDATE (HoTen, VaiTro, HoatDong, MatKhauBam) ON dbo.NGUOI_DUNG TO [quanlydien_app];
COMMIT;
GO
