USE [QuanLyDien];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF SUSER_ID(N'quanlydien_app') IS NULL
    CREATE LOGIN [quanlydien_app] WITH PASSWORD = '123456',
        DEFAULT_DATABASE = [QuanLyDien], CHECK_POLICY = OFF;

IF USER_ID(N'quanlydien_app') IS NULL
    CREATE USER [quanlydien_app] FOR LOGIN [quanlydien_app];

GRANT SELECT ON dbo.NGUOI_DUNG TO [quanlydien_app];
COMMIT;
GO
