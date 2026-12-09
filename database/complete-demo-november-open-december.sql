-- One-off maintenance of demo data, not included by init.sql.
-- Readings and payments completed here are simulated for testing.
USE [QuanLyDien];
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
DECLARE @backup nvarchar(260) = N'/var/opt/mssql/data/QuanLyDien_before_complete_nov_' + CONVERT(nvarchar(36), NEWID()) + N'.bak';
BACKUP DATABASE [QuanLyDien] TO DISK = @backup WITH COPY_ONLY, CHECKSUM;
PRINT N'Backup: ' + @backup;
BEGIN TRANSACTION;
DECLARE @nov int=(SELECT ID FROM dbo.KY_GHI_DIEN WHERE Nam=2026 AND Thang=11);
DECLARE @reader int=(SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap='ghidien' AND VaiTro=2 AND HoatDong=1);
DECLARE @clerk int=(SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap='nghiepvu' AND VaiTro=3 AND HoatDong=1);
DECLARE @manager int=(SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap='quanly' AND VaiTro=1 AND HoatDong=1);
DECLARE @cashier int=(SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap='thungan' AND VaiTro=4 AND HoatDong=1);
IF @nov IS NULL OR @reader IS NULL OR @clerk IS NULL OR @manager IS NULL OR @cashier IS NULL
    THROW 51400, N'Thiếu kỳ tháng 11 hoặc tài khoản nghiệp vụ.',1;
DECLARE @SeedNov table(Serial varchar(50) PRIMARY KEY, UsageNov decimal(12,3));
INSERT @SeedNov VALUES('CG26-CT-001',126),
('CG26-CT-002',344),
('CG26-CT-003',592),
('CG26-CT-004',185),
('CG26-CT-005',111),
('CG26-CT-006',329),
('CG26-CT-007',57),
('CG26-CT-008',140),
('CG26-CT-009',277),
('CG26-CT-010',61),
('CG26-CT-011',184),
('CG26-CT-012',200),
('CG26-CT-013',78),
('CG26-CT-014',125),
('CG26-CT-015',259),
('CG26-CT-016',426),
('CG26-CT-017',179),
('CG26-CT-018',115),
('CG26-CT-019',461),
('CG26-CT-020',152),
('CG26-CT-021',196),
('CG26-CT-022',319),
('CG26-CT-023',25),
('CG26-CT-024',125),
('CG26-CT-025',305),
('CG26-CT-026',98),
('CG26-CT-027',168),
('CG26-CT-028',341),
('CG26-CT-029',568),
('CG26-CT-030',165),
('CG26-CT-031',197),
('CG26-CT-032',442),
('CG26-CT-033',108),
('CG26-CT-034',202),
('CG26-CT-035',205),
('CG26-CT-036',44),
('CG26-CT-037',105),
('CG26-CT-038',263),
('CG26-CT-039',107),
('CG26-CT-040',127),
('CG26-CT-041',232),
('CG26-CT-042',719),
('CG26-CT-043',120),
('CG26-CT-044',107),
('CG26-CT-045',502),
('CG26-CT-046',150),
('CG26-CT-047',124),
('CG26-CT-048',236),
('CG26-CT-049',56),
('CG26-CT-050',134),
('CG26-CT-051',321),
('CG26-CT-052',65),
('CG26-CT-053',211),
('CG26-CT-054',350),
('CG26-CT-055',864),
('CG26-CT-056',108),
('CG26-CT-057',170),
('CG26-CT-058',484),
('CG26-CT-059',122),
('CG26-CT-060',132),
('CG26-CT-061',209),
('CG26-CT-062',99),
('CG26-CT-063',200),
('CG26-CT-064',234),
('CG26-CT-065',79),
('CG26-CT-066',128),
('CG26-CT-067',220),
('CG26-CT-068',683),
('CG26-CT-069',208),
('CG26-CT-070',266),
('CG26-CT-071',511),
('CG26-CT-072',198),
('CG26-CT-073',197),
('CG26-CT-074',309),
('CG26-CT-075',52),
('CG26-CT-076',201),
('CG26-CT-077',231),
('CG26-CT-078',102),
('CG26-CT-079',139),
('CG26-CT-080',253),
('CG26-CT-081',735),
('CG26-CT-082',152),
('CG26-CT-083',196),
('CG26-CT-084',458),
('CG26-CT-085',188),
('CG26-CT-086',216),
('CG26-CT-087',250),
('CG26-CT-088',48),
('CG26-CT-089',134),
('CG26-CT-090',309),
('CG26-CT-091',85),
('CG26-CT-092',147),
('CG26-CT-093',237),
('CG26-CT-094',711),
('CG26-CT-095',101),
('CG26-CT-096',291),
('CG26-CT-097',506),
('CG26-CT-098',140),
('CG26-CT-099',97),
('CG26-CT-100',329),
('CG26-CT-101',96),
('CG26-CT-102',138),
('CG26-CT-103',273),
('CG26-CT-104',93),
('CG26-CT-105',118),
('CG26-CT-106',280),
('CG26-CT-107',651),
('CG26-CT-108',179),
('CG26-CT-109',257),
('CG26-CT-110',500),
('CG26-CT-111',140),
('CG26-CT-112',138),
('CG26-CT-113',209),
('CG26-CT-114',86),
('CG26-CT-115',191),
('CG26-CT-116',335),
('CG26-CT-117',39),
('CG26-CT-118',185),
('CG26-CT-119',216),
('CG26-CT-120',57);
DECLARE @meter int,@reading int,@end decimal(12,3),@assigned int;
DECLARE @recorded int=0,@approved int=0,@adjusted int=0,@paidCount int=0,@paidAmount decimal(18,0)=0;
DECLARE readings CURSOR LOCAL FAST_FORWARD FOR
SELECT v.MeterID,r.ID,COALESCE(r.ChiSoCuoiKy,COALESCE(previous.EndReading,v.ChiSoBanDau)+s.UsageNov),a.NguoiDuocGiaoID
FROM dbo.V_KY_CONG_TO v
LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID=v.ReadingID
LEFT JOIN @SeedNov s ON s.Serial=v.Serial
LEFT JOIN dbo.PHAN_CONG_TUYEN a ON a.PeriodID=v.PeriodID AND a.RouteID=v.RouteID
OUTER APPLY(SELECT TOP(1) old.ChiSoCuoiKy EndReading FROM dbo.CHI_SO_CONG_TO old
    JOIN dbo.KY_GHI_DIEN p ON p.ID=old.PeriodID
    WHERE old.MeterID=v.MeterID AND p.NgayKetThucGhi<v.NgayKetThucGhi AND old.TrangThai=1
    ORDER BY p.NgayKetThucGhi DESC) previous
WHERE v.PeriodID=@nov AND (r.ID IS NULL OR r.TrangThai=2);
OPEN readings;
FETCH NEXT FROM readings INTO @meter,@reading,@end,@assigned;
WHILE @@FETCH_STATUS=0
BEGIN
    IF @end IS NULL OR @assigned IS NULL THROW 51401,N'Thiếu chỉ số mẫu hoặc phân công tuyến. Chưa thay đổi dữ liệu.',1;
    EXEC dbo.QLD_GhiChiSo @user=@assigned,@period=@nov,@meter=@meter,@expectedReading=@reading,@end=@end,@note=N'Hoàn tất dữ liệu mô phỏng kỳ 11 để chạy thử kỳ 12.';
    SET @recorded+=1;
    FETCH NEXT FROM readings INTO @meter,@reading,@end,@assigned;
END;
CLOSE readings;
DEALLOCATE readings;
DECLARE approvals CURSOR LOCAL FAST_FORWARD FOR SELECT ID,ChiSoCuoiKy FROM dbo.CHI_SO_CONG_TO WHERE PeriodID=@nov AND TrangThai=0;
OPEN approvals;
FETCH NEXT FROM approvals INTO @reading,@end;
WHILE @@FETCH_STATUS=0
BEGIN
    EXEC dbo.QLD_XuLyChiSo @user=@clerk,@reading=@reading,@expectedEnd=@end,@approve=1;
    SET @approved+=1;
    FETCH NEXT FROM approvals INTO @reading,@end;
END;
CLOSE approvals;
DEALLOCATE approvals;
DECLARE @request int,@invoice int;
DECLARE adjustments CURSOR LOCAL FAST_FORWARD FOR
SELECT a.ID,a.InvoiceID FROM dbo.YEU_CAU_DIEU_CHINH a JOIN dbo.HOA_DON i ON i.ID=a.InvoiceID WHERE i.PeriodID=@nov AND a.TrangThai=0;
OPEN adjustments;
FETCH NEXT FROM adjustments INTO @request,@invoice;
WHILE @@FETCH_STATUS=0
BEGIN
    EXEC dbo.QLD_DuyetDieuChinh @user=@manager,@request=@request,@invoice=@invoice,@approve=1;
    SET @adjusted+=1;
    FETCH NEXT FROM adjustments INTO @request,@invoice;
END;
CLOSE adjustments;
DEALLOCATE adjustments;
DECLARE @balance decimal(18,0);
DECLARE payments CURSOR LOCAL FAST_FORWARD FOR
SELECT i.ID,i.TongTien-COALESCE(paid.Total,0) FROM dbo.HOA_DON i
OUTER APPLY(SELECT SUM(SoTien) Total FROM dbo.GIAO_DICH_THU WHERE InvoiceID=i.ID) paid
WHERE i.PeriodID=@nov AND i.TongTien>COALESCE(paid.Total,0);
OPEN payments;
FETCH NEXT FROM payments INTO @invoice,@balance;
WHILE @@FETCH_STATUS=0
BEGIN
    EXEC dbo.QLD_ThuTien @user=@cashier,@invoice=@invoice,@amount=@balance,@method=N'Chuyển khoản';
    SET @paidCount+=1;
    SET @paidAmount+=@balance;
    FETCH NEXT FROM payments INTO @invoice,@balance;
END;
CLOSE payments;
DEALLOCATE payments;
DECLARE @dec int=(SELECT ID FROM dbo.KY_GHI_DIEN WHERE Nam=2026 AND Thang=12);
IF @dec IS NULL
BEGIN
    IF EXISTS(SELECT 1 FROM dbo.KY_GHI_DIEN WHERE NgayBatDauGhi<='20261231' AND NgayKetThucGhi>='20261201')
        THROW 51402,N'Có kỳ ghi trùng tháng 12.',1;
    INSERT dbo.KY_GHI_DIEN(Thang,Nam,NgayBatDauGhi,NgayKetThucGhi) VALUES(12,2026,'20261201','20261231');
    SET @dec=SCOPE_IDENTITY();
END;
-- Preserve existing assignments; assign unassigned active routes to ghidien.
INSERT dbo.PHAN_CONG_TUYEN(PeriodID,RouteID,NguoiDuocGiaoID)
SELECT @dec,t.ID,@reader FROM dbo.TUYEN_GHI_DIEN t WHERE t.HoatDong=1
AND NOT EXISTS(SELECT 1 FROM dbo.PHAN_CONG_TUYEN a WHERE a.PeriodID=@dec AND a.RouteID=t.ID);
IF EXISTS(SELECT 1 FROM dbo.V_KY_CONG_TO v LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID=v.ReadingID
    WHERE v.PeriodID=@nov AND (r.ID IS NULL OR r.TrangThai<>1))
    THROW 51403,N'Kỳ 11 còn chỉ số chưa hoàn tất.',1;
IF EXISTS(SELECT 1 FROM dbo.V_KY_CONG_TO v WHERE v.PeriodID=@nov
    AND NOT EXISTS(SELECT 1 FROM dbo.HOA_DON i WHERE i.ReadingID=v.ReadingID))
    THROW 51404,N'Kỳ 11 còn thiếu hóa đơn.',1;
IF EXISTS(SELECT 1 FROM dbo.HOA_DON i WHERE i.PeriodID=@nov
    AND i.TongTien<>COALESCE((SELECT SUM(SoTien) FROM dbo.GIAO_DICH_THU WHERE InvoiceID=i.ID),0))
    THROW 51405,N'Kỳ 11 còn hóa đơn chưa thanh toán đủ.',1;
IF EXISTS(SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH a JOIN dbo.HOA_DON i ON i.ID=a.InvoiceID WHERE i.PeriodID=@nov AND a.TrangThai=0)
    THROW 51406,N'Kỳ 11 còn điều chỉnh chờ duyệt.',1;
COMMIT;
SELECT @recorded ReadingsRecorded,@approved ReadingsApproved,@adjusted AdjustmentsApproved,@paidCount PaymentsAdded,@paidAmount SimulatedAmountCollected,@dec DecemberPeriodID;
SELECT p.Thang,p.Nam,COUNT(*) Meters,SUM(CASE WHEN r.ID IS NULL THEN 1 ELSE 0 END) Unrecorded,
    SUM(CASE WHEN r.TrangThai=1 THEN 1 ELSE 0 END) Confirmed
FROM dbo.V_KY_CONG_TO v JOIN dbo.KY_GHI_DIEN p ON p.ID=v.PeriodID LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.ID=v.ReadingID
WHERE p.ID IN(@nov,@dec) GROUP BY p.Thang,p.Nam;
SELECT v.HoTen,v.Serial,v.Tuyen,v.Nam,v.Thang,a.NguoiDuocGiaoID
FROM dbo.V_KY_CONG_TO v JOIN dbo.PHAN_CONG_TUYEN a ON a.PeriodID=v.PeriodID AND a.RouteID=v.RouteID
WHERE v.PeriodID=@dec AND v.Serial='CG26-CT-121' AND a.NguoiDuocGiaoID=@reader;
