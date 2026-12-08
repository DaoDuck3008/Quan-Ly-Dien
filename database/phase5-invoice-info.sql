USE [QuanLyDien];
GO
-- Phase 5: thông tin để in hóa đơn GTGT theo mẫu.
-- 1. Bảng THONG_TIN_DON_VI: thông tin cố định của công ty điện lực (bên bán), chỉ có một dòng.
-- Ký hiệu hóa đơn in ra dạng 1K<năm>T<2 chữ>, ví dụ 1K26THM: 1 = hóa đơn GTGT, K = không mã của cơ quan thuế, T = đăng ký sử dụng với cơ quan thuế.
-- 2. Thêm thông tin định danh, thuế, tài khoản cho KHACH_HANG (bên mua) và mã khách hàng.
-- Toàn bộ thông tin dưới đây là dữ liệu mô phỏng cho bài tập.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO
BEGIN TRANSACTION;
IF USER_ID(N'quanlydien_app') IS NULL
    THROW 51031, N'Tạo tài khoản SQL của ứng dụng trước khi chạy Phase 5.', 1;

IF OBJECT_ID(N'dbo.THONG_TIN_DON_VI', N'U') IS NULL
    CREATE TABLE dbo.THONG_TIN_DON_VI (
        ID tinyint NOT NULL CONSTRAINT PK_THONG_TIN_DON_VI PRIMARY KEY,
        TenDonVi nvarchar(200) NOT NULL,
        MaSoThue varchar(14) NOT NULL,
        DiaChi nvarchar(250) NOT NULL,
        DienThoai varchar(20) NOT NULL,
        SoTaiKhoan varchar(30) NOT NULL,
        NganHang nvarchar(150) NOT NULL,
        KyHieuHoaDon char(2) NOT NULL,
        CONSTRAINT CK_THONG_TIN_DON_VI_MotDong CHECK (ID = 1),
        CONSTRAINT CK_THONG_TIN_DON_VI_KyHieu CHECK (KyHieuHoaDon LIKE '[A-Z][A-Z]')
    );

IF NOT EXISTS (SELECT 1 FROM dbo.THONG_TIN_DON_VI)
    INSERT dbo.THONG_TIN_DON_VI (ID, TenDonVi, MaSoThue, DiaChi, DienThoai, SoTaiKhoan, NganHang, KyHieuHoaDon)
    VALUES (1, N'Công ty TNHH Điện lực Hoa Mai', '0109999999',
        N'Số 68 Nguyễn Văn Huyên, phường Nghĩa Đô, Hà Nội', '024 3999 6868',
        '1013579246801', N'Ngân hàng TMCP Ngoại thương Việt Nam (Vietcombank) – CN Thành Công', 'HM');

IF COL_LENGTH(N'dbo.KHACH_HANG', N'SoDinhDanh') IS NULL
    ALTER TABLE dbo.KHACH_HANG ADD
        SoDinhDanh varchar(12) NULL,
        MaSoThue varchar(14) NULL,
        SoHoChieu varchar(20) NULL,
        TenDonVi nvarchar(200) NULL,
        MaDonViQHNS varchar(7) NULL,
        SoTaiKhoan varchar(30) NULL,
        NganHang nvarchar(150) NULL,
        MaKhachHang AS (CONVERT(varchar(13), 'PD01HM' + RIGHT('0000000' + CONVERT(varchar(7), ID), 7))) PERSISTED,
        CONSTRAINT CK_KHACH_HANG_SoDinhDanh CHECK (SoDinhDanh IS NULL OR SoDinhDanh LIKE REPLICATE('[0-9]', 12)),
        CONSTRAINT CK_KHACH_HANG_SoTaiKhoan CHECK (SoTaiKhoan IS NULL OR SoTaiKhoan NOT LIKE '%[^0-9]%');
COMMIT;
GO
BEGIN TRANSACTION;
-- Số định danh cá nhân 12 số: 001 (Hà Nội) + mã thế kỷ/giới tính + năm sinh + 6 số.
-- Từ 01/07/2025 mã số thuế cá nhân là số định danh, nên MaSoThue lấy bằng SoDinhDanh.
UPDATE k SET
    SoDinhDanh = g.Cccd,
    MaSoThue = g.Cccd,
    SoHoChieu = CASE WHEN k.ID % 4 = 0
        THEN 'C' + RIGHT('0000000' + CONVERT(varchar(7), (CONVERT(bigint, k.ID) * 69621) % 10000000), 7) END,
    SoTaiKhoan = CASE k.ID % 4
        WHEN 0 THEN '0011' + RIGHT('000000000' + CONVERT(varchar(9), (CONVERT(bigint, k.ID) * 104729) % 1000000000), 9)
        WHEN 1 THEN '2151' + RIGHT('000000000' + CONVERT(varchar(9), (CONVERT(bigint, k.ID) * 130363) % 1000000000), 9)
        WHEN 2 THEN '1903' + RIGHT('000000000' + CONVERT(varchar(9), (CONVERT(bigint, k.ID) * 155921) % 1000000000), 9)
        ELSE '0' + RIGHT('000000000000' + CONVERT(varchar(12), (CONVERT(bigint, k.ID) * 179424673) % 1000000000000), 12) END,
    NganHang = CASE k.ID % 4
        WHEN 0 THEN N'Vietcombank'
        WHEN 1 THEN N'BIDV'
        WHEN 2 THEN N'Techcombank'
        ELSE N'MB Bank' END
FROM dbo.KHACH_HANG k
CROSS APPLY (SELECT '001'
    + CASE WHEN k.ID % 5 = 0 THEN CONVERT(char(1), 2 + k.ID % 2) ELSE CONVERT(char(1), k.ID % 2) END
    + CASE WHEN k.ID % 5 = 0 THEN RIGHT('0' + CONVERT(varchar(2), k.ID % 6), 2)
        ELSE CONVERT(char(2), 60 + (CONVERT(bigint, k.ID) * 7) % 40) END
    + RIGHT('000000' + CONVERT(varchar(6), (CONVERT(bigint, k.ID) * 48271) % 1000000), 6) AS Cccd) g
WHERE k.SoDinhDanh IS NULL;

GRANT SELECT ON dbo.THONG_TIN_DON_VI TO [quanlydien_app];
COMMIT;
GO
