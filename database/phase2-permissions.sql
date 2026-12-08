USE [QuanLyDien];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF USER_ID(N'quanlydien_app') IS NULL
    THROW 51020, N'Tạo tài khoản SQL của ứng dụng trước khi cấp quyền Phase 2.', 1;

GRANT SELECT ON dbo.TUYEN_GHI_DIEN TO [quanlydien_app];
GRANT SELECT ON dbo.HOA_DON TO [quanlydien_app];
GRANT SELECT, INSERT, UPDATE ON dbo.KHACH_HANG TO [quanlydien_app];
GRANT SELECT, INSERT, UPDATE ON dbo.DIEM_SU_DUNG TO [quanlydien_app];
GRANT SELECT, INSERT ON dbo.HOP_DONG TO [quanlydien_app];
GRANT SELECT, INSERT ON dbo.CONG_TO TO [quanlydien_app];
GRANT SELECT, INSERT ON dbo.KY_GHI_DIEN TO [quanlydien_app];
GRANT SELECT, INSERT, UPDATE ON dbo.PHAN_CONG_TUYEN TO [quanlydien_app];
GRANT SELECT, INSERT, UPDATE ON dbo.PHIEN_BAN_GIA TO [quanlydien_app];
GRANT SELECT, INSERT, DELETE ON dbo.MUC_GIA TO [quanlydien_app];
COMMIT;
GO
