USE [QuanLyDien];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Keep existing IDs, including the TariffID referenced by issued invoices.
IF EXISTS (
    SELECT 1
    FROM dbo.PHIEN_BAN_GIA legacy WITH (UPDLOCK, HOLDLOCK)
    JOIN dbo.PHIEN_BAN_GIA currentRate WITH (UPDLOCK, HOLDLOCK)
        ON (legacy.DenNgay IS NULL OR legacy.DenNgay >= currentRate.TuNgay)
        AND (currentRate.DenNgay IS NULL OR currentRate.DenNgay >= legacy.TuNgay)
    WHERE legacy.NhomGia = 'DEMO_SINH_HOAT' AND currentRate.NhomGia = 'SINH_HOAT'
)
    THROW 51021, N'Biểu giá DEMO_SINH_HOAT và SINH_HOAT trùng thời gian hiệu lực. Cần rà soát trước khi đổi mã.', 1;

UPDATE dbo.PHIEN_BAN_GIA SET NhomGia = 'SINH_HOAT' WHERE NhomGia = 'DEMO_SINH_HOAT';
UPDATE dbo.HOP_DONG SET NhomGia = 'SINH_HOAT' WHERE NhomGia = 'DEMO_SINH_HOAT';

IF OBJECT_ID(N'dbo.CK_PHIEN_BAN_GIA_NhomGia', N'C') IS NULL
    ALTER TABLE dbo.PHIEN_BAN_GIA WITH CHECK ADD CONSTRAINT CK_PHIEN_BAN_GIA_NhomGia CHECK (NhomGia COLLATE Latin1_General_100_BIN2 = 'SINH_HOAT' AND DATALENGTH(NhomGia) = 9);

IF OBJECT_ID(N'dbo.CK_HOP_DONG_NhomGia', N'C') IS NULL
    ALTER TABLE dbo.HOP_DONG WITH CHECK ADD CONSTRAINT CK_HOP_DONG_NhomGia CHECK (NhomGia COLLATE Latin1_General_100_BIN2 = 'SINH_HOAT' AND DATALENGTH(NhomGia) = 9);

COMMIT;
GO
