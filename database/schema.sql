-- SQL Server 2022. Run with sqlcmd -b.
-- Creates the database and initial schema without modifying an existing schema.
USE [master];
GO
IF DB_ID(N'QuanLyDien') IS NULL
    EXEC(N'CREATE DATABASE [QuanLyDien]');
GO
USE [QuanLyDien];
GO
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

-- Guard against applying a create script to a partial installation.
DECLARE @SchemaVersion int = (
    SELECT TRY_CONVERT(int, value) FROM sys.extended_properties
    WHERE class = 0 AND name = N'QuanLyDienSchemaVersion'
);
IF @SchemaVersion = 2
    RETURN;
IF EXISTS (
    SELECT 1 FROM sys.extended_properties
    WHERE class = 0 AND name = N'QuanLyDienSchemaVersion'
)
    THROW 51000, N'Schema hiện có cần được nâng cấp bằng migration riêng.', 1;

BEGIN TRANSACTION;

CREATE TABLE dbo.NGUOI_DUNG (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_NGUOI_DUNG PRIMARY KEY,
    TenDangNhap varchar(50) NOT NULL,
    MatKhauBam varchar(255) NOT NULL,
    HoTen nvarchar(100) NOT NULL,
    VaiTro tinyint NOT NULL,
    HoatDong bit NOT NULL CONSTRAINT DF_NGUOI_DUNG_HoatDong DEFAULT (1),
    CONSTRAINT UQ_NGUOI_DUNG_TenDangNhap UNIQUE (TenDangNhap),
    CONSTRAINT CK_NGUOI_DUNG_VaiTro CHECK (VaiTro BETWEEN 1 AND 4)
);

CREATE TABLE dbo.KHACH_HANG (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KHACH_HANG PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    DienThoai varchar(20) NULL,
    DiaChiLienHe nvarchar(250) NULL
);

CREATE TABLE dbo.TUYEN_GHI_DIEN (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TUYEN_GHI_DIEN PRIMARY KEY,
    MaTuyen varchar(20) NOT NULL,
    TenTuyen nvarchar(100) NOT NULL,
    HoatDong bit NOT NULL CONSTRAINT DF_TUYEN_GHI_DIEN_HoatDong DEFAULT (1),
    CONSTRAINT UQ_TUYEN_GHI_DIEN_MaTuyen UNIQUE (MaTuyen)
);

CREATE TABLE dbo.KY_GHI_DIEN (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KY_GHI_DIEN PRIMARY KEY,
    Thang tinyint NOT NULL,
    Nam smallint NOT NULL,
    NgayBatDauGhi date NOT NULL,
    NgayKetThucGhi date NOT NULL,
    CONSTRAINT UQ_KY_GHI_DIEN_Nam_Thang UNIQUE (Nam, Thang),
    CONSTRAINT CK_KY_GHI_DIEN_Thang CHECK (Thang BETWEEN 1 AND 12),
    CONSTRAINT CK_KY_GHI_DIEN_Nam CHECK (Nam BETWEEN 1 AND 9999),
    CONSTRAINT CK_KY_GHI_DIEN_KhoangNgay CHECK (NgayKetThucGhi >= NgayBatDauGhi)
);

CREATE TABLE dbo.PHIEN_BAN_GIA (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PHIEN_BAN_GIA PRIMARY KEY,
    TenBieuGia nvarchar(100) NOT NULL,
    NhomGia varchar(20) NOT NULL,
    TuNgay date NOT NULL,
    DenNgay date NULL,
    ThueSuat decimal(5,2) NOT NULL,
    CONSTRAINT CK_PHIEN_BAN_GIA_NhomGia CHECK (NhomGia COLLATE Latin1_General_100_BIN2 = 'SINH_HOAT' AND DATALENGTH(NhomGia) = 9),
    CONSTRAINT UQ_PHIEN_BAN_GIA_NhomGia_TuNgay UNIQUE (NhomGia, TuNgay),
    CONSTRAINT CK_PHIEN_BAN_GIA_KhoangNgay CHECK (DenNgay IS NULL OR DenNgay >= TuNgay),
    CONSTRAINT CK_PHIEN_BAN_GIA_ThueSuat CHECK (ThueSuat BETWEEN 0 AND 100)
);

CREATE TABLE dbo.DIEM_SU_DUNG (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DIEM_SU_DUNG PRIMARY KEY,
    CustomerID int NOT NULL,
    RouteID int NOT NULL,
    DiaChi nvarchar(250) NOT NULL,
    HoatDong bit NOT NULL CONSTRAINT DF_DIEM_SU_DUNG_HoatDong DEFAULT (1),
    CONSTRAINT FK_DIEM_SU_DUNG_CustomerID FOREIGN KEY (CustomerID) REFERENCES dbo.KHACH_HANG (ID),
    CONSTRAINT FK_DIEM_SU_DUNG_RouteID FOREIGN KEY (RouteID) REFERENCES dbo.TUYEN_GHI_DIEN (ID)
);

CREATE TABLE dbo.HOP_DONG (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_HOP_DONG PRIMARY KEY,
    MaHopDong varchar(30) NOT NULL,
    PointID int NOT NULL,
    NhomGia varchar(20) NOT NULL,
    NgayHieuLuc date NOT NULL,
    NgayKetThuc date NULL,
    CONSTRAINT CK_HOP_DONG_NhomGia CHECK (NhomGia COLLATE Latin1_General_100_BIN2 = 'SINH_HOAT' AND DATALENGTH(NhomGia) = 9),
    CONSTRAINT UQ_HOP_DONG_MaHopDong UNIQUE (MaHopDong),
    CONSTRAINT FK_HOP_DONG_PointID FOREIGN KEY (PointID) REFERENCES dbo.DIEM_SU_DUNG (ID),
    CONSTRAINT CK_HOP_DONG_KhoangNgay CHECK (NgayKetThuc IS NULL OR NgayKetThuc >= NgayHieuLuc)
);

CREATE TABLE dbo.CONG_TO (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CONG_TO PRIMARY KEY,
    PointID int NOT NULL,
    Serial varchar(50) NOT NULL,
    NgayLap date NOT NULL,
    NgayThao date NULL,
    ChiSoBanDau decimal(12,3) NOT NULL,
    CONSTRAINT UQ_CONG_TO_Serial UNIQUE (Serial),
    CONSTRAINT FK_CONG_TO_PointID FOREIGN KEY (PointID) REFERENCES dbo.DIEM_SU_DUNG (ID),
    CONSTRAINT CK_CONG_TO_KhoangNgay CHECK (NgayThao IS NULL OR NgayThao >= NgayLap),
    CONSTRAINT CK_CONG_TO_ChiSoBanDau CHECK (ChiSoBanDau >= 0)
);

CREATE TABLE dbo.PHAN_CONG_TUYEN (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PHAN_CONG_TUYEN PRIMARY KEY,
    PeriodID int NOT NULL,
    RouteID int NOT NULL,
    NguoiDuocGiaoID int NOT NULL,
    CONSTRAINT UQ_PHAN_CONG_TUYEN_PeriodID_RouteID UNIQUE (PeriodID, RouteID),
    CONSTRAINT FK_PHAN_CONG_TUYEN_PeriodID FOREIGN KEY (PeriodID) REFERENCES dbo.KY_GHI_DIEN (ID),
    CONSTRAINT FK_PHAN_CONG_TUYEN_RouteID FOREIGN KEY (RouteID) REFERENCES dbo.TUYEN_GHI_DIEN (ID),
    CONSTRAINT FK_PHAN_CONG_TUYEN_NguoiDuocGiaoID FOREIGN KEY (NguoiDuocGiaoID) REFERENCES dbo.NGUOI_DUNG (ID)
);

CREATE TABLE dbo.CHI_SO_CONG_TO (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CHI_SO_CONG_TO PRIMARY KEY,
    MeterID int NOT NULL,
    PeriodID int NOT NULL,
    NguoiGhiID int NOT NULL,
    NgayGhi date NOT NULL,
    ChiSoDauKy decimal(12,3) NOT NULL,
    ChiSoCuoiKy decimal(12,3) NOT NULL,
    GhiChu nvarchar(250) NULL,
    TrangThai tinyint NOT NULL CONSTRAINT DF_CHI_SO_CONG_TO_TrangThai DEFAULT (0),
    NguoiXuLyID int NULL,
    ThoiDiemXuLy datetime2(0) NULL,
    LyDoTraLai nvarchar(250) NULL,
    CONSTRAINT UQ_CHI_SO_CONG_TO_MeterID_PeriodID UNIQUE (MeterID, PeriodID),
    CONSTRAINT FK_CHI_SO_CONG_TO_MeterID FOREIGN KEY (MeterID) REFERENCES dbo.CONG_TO (ID),
    CONSTRAINT FK_CHI_SO_CONG_TO_PeriodID FOREIGN KEY (PeriodID) REFERENCES dbo.KY_GHI_DIEN (ID),
    CONSTRAINT FK_CHI_SO_CONG_TO_NguoiGhiID FOREIGN KEY (NguoiGhiID) REFERENCES dbo.NGUOI_DUNG (ID),
    CONSTRAINT FK_CHI_SO_CONG_TO_NguoiXuLyID FOREIGN KEY (NguoiXuLyID) REFERENCES dbo.NGUOI_DUNG (ID),
    CONSTRAINT CK_CHI_SO_CONG_TO_ChiSo CHECK (ChiSoDauKy >= 0 AND ChiSoCuoiKy >= ChiSoDauKy),
    CONSTRAINT CK_CHI_SO_CONG_TO_TrangThai CHECK ((TrangThai = 0 AND NguoiXuLyID IS NULL AND ThoiDiemXuLy IS NULL)
        OR (TrangThai IN (1, 2) AND NguoiXuLyID IS NOT NULL AND ThoiDiemXuLy IS NOT NULL)),
    CONSTRAINT CK_CHI_SO_CONG_TO_LyDoTraLai CHECK (TrangThai <> 2 OR NULLIF(LTRIM(RTRIM(LyDoTraLai)), N'') IS NOT NULL)
);

CREATE TABLE dbo.MUC_GIA (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MUC_GIA PRIMARY KEY,
    TariffID int NOT NULL,
    Bac tinyint NOT NULL,
    MucTu decimal(12,3) NOT NULL,
    MucDen decimal(12,3) NULL,
    DonGia decimal(12,2) NOT NULL,
    CONSTRAINT UQ_MUC_GIA_TariffID_Bac UNIQUE (TariffID, Bac),
    CONSTRAINT FK_MUC_GIA_TariffID FOREIGN KEY (TariffID) REFERENCES dbo.PHIEN_BAN_GIA (ID),
    CONSTRAINT CK_MUC_GIA_Bac CHECK (Bac > 0),
    CONSTRAINT CK_MUC_GIA_KhoangMuc CHECK (MucTu >= 0 AND (MucDen IS NULL OR MucDen > MucTu)),
    CONSTRAINT CK_MUC_GIA_DonGia CHECK (DonGia > 0)
);

-- Derive PointID from the meter and PeriodID from the reading.
-- The application checks that the contract uses that point before issuing the invoice.
CREATE TABLE dbo.HOA_DON (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_HOA_DON PRIMARY KEY,
    ContractID int NOT NULL,
    ReadingID int NOT NULL,
    PointID int NOT NULL,
    PeriodID int NOT NULL,
    TariffID int NOT NULL,
    NgayLap datetime2(0) NOT NULL,
    ThueSuatApDung decimal(5,2) NOT NULL,
    TienTruocThue decimal(18,0) NOT NULL,
    TienThue decimal(18,0) NOT NULL,
    TongTien decimal(18,0) NOT NULL,
    CONSTRAINT UQ_HOA_DON_ReadingID UNIQUE (ReadingID),
    CONSTRAINT UQ_HOA_DON_PointID_PeriodID UNIQUE (PointID, PeriodID),
    CONSTRAINT FK_HOA_DON_ContractID FOREIGN KEY (ContractID) REFERENCES dbo.HOP_DONG (ID),
    CONSTRAINT FK_HOA_DON_ReadingID FOREIGN KEY (ReadingID) REFERENCES dbo.CHI_SO_CONG_TO (ID),
    CONSTRAINT FK_HOA_DON_PointID FOREIGN KEY (PointID) REFERENCES dbo.DIEM_SU_DUNG (ID),
    CONSTRAINT FK_HOA_DON_PeriodID FOREIGN KEY (PeriodID) REFERENCES dbo.KY_GHI_DIEN (ID),
    CONSTRAINT FK_HOA_DON_TariffID FOREIGN KEY (TariffID) REFERENCES dbo.PHIEN_BAN_GIA (ID),
    CONSTRAINT CK_HOA_DON_ThueSuatApDung CHECK (ThueSuatApDung BETWEEN 0 AND 100),
    CONSTRAINT CK_HOA_DON_Tien CHECK (TienTruocThue >= 0 AND TienThue >= 0 AND TongTien = TienTruocThue + TienThue)
);

CREATE TABLE dbo.CHI_TIET_HOA_DON (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CHI_TIET_HOA_DON PRIMARY KEY,
    InvoiceID int NOT NULL,
    TariffLineID int NOT NULL,
    SanLuong decimal(12,3) NOT NULL,
    DonGiaApDung decimal(12,2) NOT NULL,
    ThanhTien decimal(18,0) NOT NULL,
    CONSTRAINT UQ_CHI_TIET_HOA_DON_InvoiceID_TariffLineID UNIQUE (InvoiceID, TariffLineID),
    CONSTRAINT FK_CHI_TIET_HOA_DON_InvoiceID FOREIGN KEY (InvoiceID) REFERENCES dbo.HOA_DON (ID),
    CONSTRAINT FK_CHI_TIET_HOA_DON_TariffLineID FOREIGN KEY (TariffLineID) REFERENCES dbo.MUC_GIA (ID),
    CONSTRAINT CK_CHI_TIET_HOA_DON_GiaTri CHECK (SanLuong > 0 AND DonGiaApDung > 0 AND ThanhTien = ROUND(SanLuong * DonGiaApDung, 0))
);

CREATE TABLE dbo.GIAO_DICH_THU (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_GIAO_DICH_THU PRIMARY KEY,
    InvoiceID int NOT NULL,
    NguoiThuID int NOT NULL,
    NgayThu datetime2(0) NOT NULL,
    SoTien decimal(18,0) NOT NULL,
    HinhThuc nvarchar(30) NULL,
    CONSTRAINT FK_GIAO_DICH_THU_InvoiceID FOREIGN KEY (InvoiceID) REFERENCES dbo.HOA_DON (ID),
    CONSTRAINT FK_GIAO_DICH_THU_NguoiThuID FOREIGN KEY (NguoiThuID) REFERENCES dbo.NGUOI_DUNG (ID),
    CONSTRAINT CK_GIAO_DICH_THU_SoTien CHECK (SoTien > 0)
);

CREATE TABLE dbo.YEU_CAU_DIEU_CHINH (
    ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_YEU_CAU_DIEU_CHINH PRIMARY KEY,
    InvoiceID int NOT NULL,
    ChiSoCu decimal(12,3) NOT NULL,
    ChiSoDeNghi decimal(12,3) NOT NULL,
    LyDo nvarchar(500) NOT NULL,
    NguoiYeuCauID int NOT NULL,
    ThoiDiemYeuCau datetime2(0) NOT NULL,
    TrangThai tinyint NOT NULL CONSTRAINT DF_YEU_CAU_DIEU_CHINH_TrangThai DEFAULT (0),
    NguoiDuyetID int NULL,
    ThoiDiemXuLy datetime2(0) NULL,
    LyDoTuChoi nvarchar(500) NULL,
    CONSTRAINT FK_YEU_CAU_DIEU_CHINH_InvoiceID FOREIGN KEY (InvoiceID) REFERENCES dbo.HOA_DON (ID),
    CONSTRAINT FK_YEU_CAU_DIEU_CHINH_NguoiYeuCauID FOREIGN KEY (NguoiYeuCauID) REFERENCES dbo.NGUOI_DUNG (ID),
    CONSTRAINT FK_YEU_CAU_DIEU_CHINH_NguoiDuyetID FOREIGN KEY (NguoiDuyetID) REFERENCES dbo.NGUOI_DUNG (ID),
    CONSTRAINT CK_YEU_CAU_DIEU_CHINH_ChiSo CHECK (ChiSoCu >= 0 AND ChiSoDeNghi >= 0 AND ChiSoDeNghi <> ChiSoCu),
    CONSTRAINT CK_YEU_CAU_DIEU_CHINH_LyDo CHECK (NULLIF(LTRIM(RTRIM(LyDo)), N'') IS NOT NULL),
    CONSTRAINT CK_YEU_CAU_DIEU_CHINH_TrangThai CHECK ((TrangThai = 0 AND NguoiDuyetID IS NULL AND ThoiDiemXuLy IS NULL)
        OR (TrangThai IN (1, 2) AND NguoiDuyetID IS NOT NULL AND ThoiDiemXuLy >= ThoiDiemYeuCau
            AND ThoiDiemXuLy IS NOT NULL)),
    CONSTRAINT CK_YEU_CAU_DIEU_CHINH_LyDoTuChoi CHECK (TrangThai <> 2 OR NULLIF(LTRIM(RTRIM(LyDoTuChoi)), N'') IS NOT NULL)
);

CREATE UNIQUE INDEX UX_CONG_TO_MotCongToDangLap
    ON dbo.CONG_TO (PointID) WHERE NgayThao IS NULL;

CREATE UNIQUE INDEX UX_YEU_CAU_DIEU_CHINH_MotYeuCauChoDuyet
    ON dbo.YEU_CAU_DIEU_CHINH (InvoiceID) WHERE TrangThai = 0;

CREATE INDEX IX_GIAO_DICH_THU_InvoiceID ON dbo.GIAO_DICH_THU (InvoiceID);
CREATE INDEX IX_CHI_SO_CONG_TO_PeriodID ON dbo.CHI_SO_CONG_TO (PeriodID);
CREATE INDEX IX_HOP_DONG_PointID_NgayHieuLuc ON dbo.HOP_DONG (PointID, NgayHieuLuc);

EXEC sys.sp_addextendedproperty @name=N'QuanLyDienSchemaVersion', @value=2;
COMMIT TRANSACTION;
GO
