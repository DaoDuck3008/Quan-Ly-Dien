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
BEGIN TRANSACTION;

DECLARE @LockResult int;
EXEC @LockResult = sys.sp_getapplock
    @Resource = 'QuanLyDien:CauGiay2026Seed', @LockMode = 'Exclusive', @LockTimeout = 10000;
IF @LockResult < 0 THROW 51010, N'Không lấy được khóa nạp dữ liệu mẫu.', 1;

IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 0 AND name = N'QuanLyDienCauGiay2026Seed')
BEGIN
    COMMIT;
    RETURN;
END;

-- Existing accounts are preserved.
INSERT dbo.NGUOI_DUNG (TenDangNhap, HoTen, VaiTro, MatKhauBam)
SELECT seed.Login, seed.FullName, seed.RoleId, seed.PasswordHash
FROM (VALUES
    ('quanly', N'Quản lý demo', 1, 'pbkdf2-sha256$600000$Vii11xFBPOwaA+Jeu+fwnw==$UvSvXDkZIsmIEwwoVDFvweTr0EtfSXnT96fJ8jJFrvA='),
    ('ghidien', N'Nhân viên ghi điện demo', 2, 'pbkdf2-sha256$600000$7GLMU641GWC6bOtjLKj9AA==$sVy/Xkhda/5on9fMUAiFeyhPpuGEWwR+AcY58J8ly4M='),
    ('nghiepvu', N'Nhân viên nghiệp vụ demo', 3, 'pbkdf2-sha256$600000$HA++7igKMBcXqn82GZoG7Q==$ZMP70nSvPadYq8nzskhdvWWUQOkO2nizrKpdyLGSmmk='),
    ('thungan', N'Thu ngân demo', 4, 'pbkdf2-sha256$600000$PX5M44Ddi7IOclZe7dpLDQ==$rgLYSOaZbI3X9K9qg69ZijUXwNmQ12x8wC5hr/24/YA=')
) AS seed(Login, FullName, RoleId, PasswordHash)
WHERE NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG u WHERE u.TenDangNhap = seed.Login);

DECLARE @Reader int = (SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'ghidien' AND VaiTro = 2);
DECLARE @Clerk int = (SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'nghiepvu' AND VaiTro = 3);
DECLARE @Cashier int = (SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'thungan' AND VaiTro = 4);
IF @Reader IS NULL OR @Clerk IS NULL OR @Cashier IS NULL
    THROW 51011, N'Tài khoản demo trùng tên với tài khoản có vai trò khác.', 1;

-- Remove the original sample only. Foreign keys stop the replacement if unrelated
-- records still depend on an old sample contract, meter, route or tariff.
DECLARE @DemoRoute int = (SELECT ID FROM dbo.TUYEN_GHI_DIEN WHERE MaTuyen = 'DEMO-T01');
DECLARE @DemoPeriods table (ID int PRIMARY KEY);
DECLARE @DemoContracts table (ID int PRIMARY KEY, PointID int);
DECLARE @DemoMeters table (ID int PRIMARY KEY);
DECLARE @DemoCustomers table (ID int PRIMARY KEY);
DECLARE @DemoInvoices table (ID int PRIMARY KEY);
DECLARE @DemoTariffs table (ID int PRIMARY KEY);

IF @DemoRoute IS NOT NULL
BEGIN
    INSERT @DemoPeriods
    SELECT p.ID FROM dbo.KY_GHI_DIEN p JOIN dbo.PHAN_CONG_TUYEN a ON a.PeriodID = p.ID
    WHERE a.RouteID = @DemoRoute AND p.Nam = 2026 AND p.Thang = 12
        AND p.NgayBatDauGhi = '20261201' AND p.NgayKetThucGhi = '20261231';

    INSERT @DemoContracts
    SELECT h.ID, h.PointID FROM dbo.HOP_DONG h
    JOIN dbo.DIEM_SU_DUNG p ON p.ID = h.PointID
    JOIN dbo.KHACH_HANG k ON k.ID = p.CustomerID
    WHERE p.RouteID = @DemoRoute AND h.MaHopDong IN ('DEMO-HD01','DEMO-HD02','DEMO-HD03','DEMO-HD04','DEMO-HD05')
        AND k.DiaChiLienHe LIKE N'% Hoa Mai · Demo QLD';

    INSERT @DemoMeters
    SELECT c.ID FROM dbo.CONG_TO c JOIN @DemoContracts h ON h.PointID = c.PointID
    WHERE c.Serial IN ('DEMO-CT01','DEMO-CT02','DEMO-CT03','DEMO-CT04','DEMO-CT05');

    INSERT @DemoCustomers
    SELECT DISTINCT p.CustomerID FROM dbo.DIEM_SU_DUNG p JOIN @DemoContracts h ON h.PointID = p.ID;

    INSERT @DemoTariffs
    SELECT ID FROM dbo.PHIEN_BAN_GIA
    WHERE TenBieuGia = N'Biểu giá sinh hoạt mô phỏng' AND TuNgay = '20261201' AND NhomGia = 'SINH_HOAT';

    INSERT @DemoInvoices
    SELECT i.ID FROM dbo.HOA_DON i JOIN @DemoContracts h ON h.ID = i.ContractID
    JOIN @DemoPeriods p ON p.ID = i.PeriodID JOIN @DemoTariffs v ON v.ID = i.TariffID;

    DELETE a FROM dbo.YEU_CAU_DIEU_CHINH a JOIN @DemoInvoices i ON i.ID = a.InvoiceID;
    DELETE t FROM dbo.GIAO_DICH_THU t JOIN @DemoInvoices i ON i.ID = t.InvoiceID;
    DELETE l FROM dbo.CHI_TIET_HOA_DON l JOIN @DemoInvoices i ON i.ID = l.InvoiceID;
    DELETE i FROM dbo.HOA_DON i JOIN @DemoInvoices d ON d.ID = i.ID;
    DELETE r FROM dbo.CHI_SO_CONG_TO r JOIN @DemoMeters c ON c.ID = r.MeterID JOIN @DemoPeriods p ON p.ID = r.PeriodID;
    DELETE c FROM dbo.CONG_TO c JOIN @DemoMeters d ON d.ID = c.ID;
    DELETE h FROM dbo.HOP_DONG h JOIN @DemoContracts d ON d.ID = h.ID;
    DELETE p FROM dbo.DIEM_SU_DUNG p JOIN @DemoContracts d ON d.PointID = p.ID;
    DELETE k FROM dbo.KHACH_HANG k JOIN @DemoCustomers d ON d.ID = k.ID
    WHERE NOT EXISTS (SELECT 1 FROM dbo.DIEM_SU_DUNG p WHERE p.CustomerID = k.ID);
    DELETE a FROM dbo.PHAN_CONG_TUYEN a JOIN @DemoPeriods d ON d.ID = a.PeriodID WHERE a.RouteID = @DemoRoute;
    DELETE p FROM dbo.KY_GHI_DIEN p JOIN @DemoPeriods d ON d.ID = p.ID
    WHERE NOT EXISTS (SELECT 1 FROM dbo.PHAN_CONG_TUYEN a WHERE a.PeriodID = p.ID)
      AND NOT EXISTS (SELECT 1 FROM dbo.CHI_SO_CONG_TO r WHERE r.PeriodID = p.ID)
      AND NOT EXISTS (SELECT 1 FROM dbo.HOA_DON i WHERE i.PeriodID = p.ID);
    DELETE g FROM dbo.MUC_GIA g JOIN @DemoTariffs d ON d.ID = g.TariffID
    WHERE NOT EXISTS (SELECT 1 FROM dbo.HOA_DON i WHERE i.TariffID = d.ID);
    DELETE v FROM dbo.PHIEN_BAN_GIA v JOIN @DemoTariffs d ON d.ID = v.ID
    WHERE NOT EXISTS (SELECT 1 FROM dbo.HOA_DON i WHERE i.TariffID = v.ID);
    DELETE dbo.TUYEN_GHI_DIEN WHERE ID = @DemoRoute
      AND NOT EXISTS (SELECT 1 FROM dbo.DIEM_SU_DUNG p WHERE p.RouteID = @DemoRoute)
      AND NOT EXISTS (SELECT 1 FROM dbo.PHAN_CONG_TUYEN a WHERE a.RouteID = @DemoRoute);
END;

IF EXISTS (SELECT 1 FROM dbo.KY_GHI_DIEN WHERE NgayBatDauGhi <= '20261130' AND NgayKetThucGhi >= '20260901')
    OR EXISTS (SELECT 1 FROM dbo.KY_GHI_DIEN WHERE Nam = 2026 AND Thang IN (9,10,11))
    OR EXISTS (SELECT 1 FROM dbo.PHIEN_BAN_GIA WHERE NhomGia = 'SINH_HOAT'
        AND (DenNgay IS NULL OR DenNgay >= '20260901'))
    THROW 51012, N'Có kỳ ghi hoặc biểu giá ngoài bộ mẫu trùng phạm vi nạp. Chưa thay đổi dữ liệu.', 1;

DECLARE @Routes table (RouteNo int PRIMARY KEY, Code varchar(20), Street nvarchar(80), Ward nvarchar(30));
INSERT @Routes VALUES
    (1,'CG-T01',N'Trần Thái Tông',N'Cầu Giấy'), (2,'CG-T02',N'Dịch Vọng Hậu',N'Cầu Giấy'),
    (3,'CG-T03',N'Trần Quốc Vượng',N'Cầu Giấy'), (4,'CG-T04',N'Trung Kính',N'Yên Hòa'),
    (5,'CG-T05',N'Nguyễn Khang',N'Yên Hòa'), (6,'CG-T06',N'Hoàng Quốc Việt',N'Nghĩa Đô');

DECLARE @RouteIds table (Code varchar(20) PRIMARY KEY, ID int);
INSERT dbo.TUYEN_GHI_DIEN (MaTuyen,TenTuyen)
OUTPUT inserted.MaTuyen, inserted.ID INTO @RouteIds
SELECT Code, CONCAT(Street,N' · ',Ward) FROM @Routes;

DECLARE @Periods table (MonthNo tinyint PRIMARY KEY, ID int, EndOn date);
INSERT dbo.KY_GHI_DIEN (Thang,Nam,NgayBatDauGhi,NgayKetThucGhi)
OUTPUT inserted.Thang, inserted.ID, inserted.NgayKetThucGhi INTO @Periods
SELECT m, 2026, DATEFROMPARTS(2026,m,1), EOMONTH(DATEFROMPARTS(2026,m,1)) FROM (VALUES (9),(10),(11)) months(m);
INSERT dbo.PHAN_CONG_TUYEN (PeriodID,RouteID,NguoiDuocGiaoID)
SELECT p.ID, t.ID, @Reader FROM @Periods p CROSS JOIN @RouteIds t;

-- Sep and Oct are fictional prices. November uses Appendix 4 of Decision 2892/QD-BCT.
-- https://www.evn.com.vn/userfile/User/tcdl/files/2026/11/1_QD-BCT_2026_2892-20261104131123509.pdf#page=3
DECLARE @Tariffs table (StartOn date PRIMARY KEY, ID int);
INSERT dbo.PHIEN_BAN_GIA (TenBieuGia,NhomGia,TuNgay,DenNgay,ThueSuat)
OUTPUT inserted.TuNgay, inserted.ID INTO @Tariffs
VALUES (N'Sinh hoạt 09/2026 (mô phỏng)','SINH_HOAT','20260901','20260930',8),
       (N'Sinh hoạt 10/2026 (mô phỏng)','SINH_HOAT','20261001','20261031',8),
       (N'Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT','SINH_HOAT','20261101',NULL,8);
INSERT dbo.MUC_GIA (TariffID,Bac,MucTu,MucDen,DonGia)
SELECT v.ID, band, minKwh, maxKwh, CASE MONTH(v.StartOn) WHEN 9 THEN sep WHEN 10 THEN oct ELSE nov END
FROM @Tariffs v CROSS JOIN (VALUES
    (1,0,100,1940,1920,1901), (2,100,200,2320,2305,2289), (3,200,400,2940,2915,2894),
    (4,400,700,3510,3485,3456), (5,700,NULL,3910,3880,3844)
) prices(band,minKwh,maxKwh,sep,oct,nov);

-- Fictional household records. Masked phone numbers are deliberately non-dialable.
DECLARE @Households table (
    Seq int PRIMARY KEY, RouteNo int, CustomerName nvarchar(100), Phone varchar(20), Premise nvarchar(40),
    InitialReading int, UsageSep int, UsageOct int, UsageNov int
);
INSERT @Households VALUES
    (1,1,N'Hà Văn Sơn','090 5XX 1001',N'Căn 01, ngõ 51,',9334,174,140,126),
    (2,1,N'Nguyễn Gia Huy','088 6XX 1002',N'Số 15,',23531,435,380,344),
    (3,1,N'Phan Hà Vy','090 3XX 1003',N'Số 21,',18705,717,647,592),
    (4,1,N'Ngô Anh Quân','038 6XX 1004',N'Số 24,',12851,208,197,185),
    (5,1,N'Đinh Thanh Thủy','086 3XX 1005',N'Căn 05, ngõ 51,',6211,132,142,111),
    (6,1,N'Hoàng Minh Quân','097 9XX 1006',N'Số 36,',24953,383,360,329),
    (7,1,N'Phan Mai Trang','091 5XX 1007',N'Số 39,',6573,96,69,57),
    (8,1,N'Trần Thảo Vy','086 7XX 1008',N'Số 45,',16493,144,139,140),
    (9,1,N'Lương Khánh An','098 2XX 1009',N'Căn 09, ngõ 51,',19710,348,307,277),
    (10,1,N'Phạm Hải Đăng','098 8XX 1010',N'Số 54,',13559,49,75,61),
    (11,1,N'Ngô Tuấn Minh','088 7XX 1011',N'Số 60,',25030,196,202,184),
    (12,1,N'Hoàng Khánh An','091 6XX 1012',N'Số 66,',6035,241,222,200),
    (13,1,N'Phan Quang Thái','086 6XX 1013',N'Căn 13, ngõ 51,',11917,96,72,78),
    (14,1,N'Lê Kim Oanh','090 5XX 1014',N'Số 75,',12620,160,125,125),
    (15,1,N'Nguyễn Tuấn Anh','093 9XX 1015',N'Số 81,',13746,299,293,259),
    (16,1,N'Vũ Hà Vy','038 5XX 1016',N'Số 84,',15890,506,454,426),
    (17,1,N'Phạm Gia Huy','091 4XX 1017',N'Căn 17, ngõ 51,',2544,226,216,179),
    (18,1,N'Nguyễn Khánh An','098 7XX 1018',N'Số 96,',16126,126,139,115),
    (19,1,N'Ngô Quang Dũng','035 4XX 1019',N'Số 99,',24634,548,492,461),
    (20,1,N'Phạm Phương Nga','091 7XX 1020',N'Số 105,',7635,180,185,152),
    (21,2,N'Đỗ Văn Sơn','093 4XX 1021',N'Căn 01, ngõ 57,',1712,239,216,196),
    (22,2,N'Vũ Hồng Ngọc','093 6XX 1022',N'Số 16,',6858,380,334,319),
    (23,2,N'Nguyễn Ngọc Trâm','083 8XX 1023',N'Số 22,',20306,43,58,25),
    (24,2,N'Lê Phương Thảo','093 6XX 1024',N'Số 25,',10302,143,120,125),
    (25,2,N'Vũ Thanh Bình','097 9XX 1025',N'Căn 05, ngõ 57,',17501,372,332,305),
    (26,2,N'Bùi Thuỳ Linh','088 5XX 1026',N'Số 37,',17849,112,112,98),
    (27,2,N'Lê Huy Hoàng','097 7XX 1027',N'Số 40,',22463,231,184,168),
    (28,2,N'Lê Bảo Ngọc','088 7XX 1028',N'Số 46,',16355,393,366,341),
    (29,2,N'Trần Nhật Minh','091 1XX 1029',N'Căn 09, ngõ 57,',1827,672,618,568),
    (30,2,N'Lương Hồng Ngọc','086 2XX 1030',N'Số 55,',6379,202,179,165),
    (31,2,N'Vũ Mạnh Tuấn','088 2XX 1031',N'Số 61,',9334,242,217,197),
    (32,2,N'Vũ Nhật Minh','098 5XX 1032',N'Số 67,',18100,520,493,442),
    (33,2,N'Phạm Thanh Bình','032 9XX 1033',N'Căn 13, ngõ 57,',5697,144,147,108),
    (34,2,N'Trần Thuỳ Linh','091 7XX 1034',N'Số 76,',14767,248,206,202),
    (35,2,N'Phạm Văn Sơn','093 8XX 1035',N'Số 82,',12830,279,246,205),
    (36,2,N'Vũ Tuấn Anh','097 1XX 1036',N'Số 85,',11865,67,49,44),
    (37,2,N'Hà Phương Nga','096 4XX 1037',N'Căn 17, ngõ 57,',18616,123,109,105),
    (38,2,N'Hoàng Hải Nam','096 0XX 1038',N'Số 97,',4964,308,282,263),
    (39,2,N'Mai Hà My','091 6XX 1039',N'Số 100,',3117,122,95,107),
    (40,2,N'Nguyễn Phương Uyên','096 5XX 1040',N'Số 106,',24699,175,150,127),
    (41,3,N'Nguyễn Hồng Ngọc','096 7XX 1041',N'Căn 01, ngõ 63,',20371,308,271,232),
    (42,3,N'Đặng Huy Hoàng','086 2XX 1042',N'Số 17,',19260,834,779,719),
    (43,3,N'Đỗ Tuấn Minh','038 7XX 1043',N'Số 23,',12199,147,132,120),
    (44,3,N'Đinh Hải Đăng','032 9XX 1044',N'Số 26,',15774,131,115,107),
    (45,3,N'Cao Mai Trang','035 2XX 1045',N'Căn 05, ngõ 63,',8771,632,581,502),
    (46,3,N'Đỗ Minh Quân','038 9XX 1046',N'Số 38,',19248,176,162,150),
    (47,3,N'Mai Quốc Việt','097 9XX 1047',N'Số 41,',11639,163,157,124),
    (48,3,N'Lương Hà Thanh','032 4XX 1048',N'Số 47,',17684,267,262,236),
    (49,3,N'Cao Thanh Hòa','088 2XX 1049',N'Căn 09, ngõ 63,',11461,86,76,56),
    (50,3,N'Phạm Văn An','086 3XX 1050',N'Số 56,',20137,134,141,134),
    (51,3,N'Vũ Thu Hằng','086 1XX 1051',N'Số 62,',21632,370,322,321),
    (52,3,N'Vũ Đức Huy','038 9XX 1052',N'Số 68,',24205,89,80,65),
    (53,3,N'Lương Tuấn Minh','090 7XX 1053',N'Căn 13, ngõ 63,',7847,230,208,211),
    (54,3,N'Bùi Minh Quân','032 9XX 1054',N'Số 77,',11040,402,381,350),
    (55,3,N'Mai Thị Thúy','093 0XX 1055',N'Số 83,',20763,1023,950,864),
    (56,3,N'Ngô Hà My','093 5XX 1056',N'Số 86,',16205,129,140,108),
    (57,3,N'Đinh Mai Trang','090 3XX 1057',N'Căn 17, ngõ 63,',5842,210,189,170),
    (58,3,N'Vũ Gia Huy','083 0XX 1058',N'Số 98,',24207,569,530,484),
    (59,3,N'Bùi Bảo Châu','086 9XX 1059',N'Số 101,',15683,144,138,122),
    (60,3,N'Hoàng Đức Huy','090 3XX 1060',N'Số 107,',18720,148,132,132),
    (61,4,N'Trần Thùy Dương','093 2XX 1061',N'Căn 01, ngõ 69,',20514,265,251,209),
    (62,4,N'Lê Thị Tâm','093 5XX 1062',N'Số 18,',9837,112,110,99),
    (63,4,N'Mai Phương Thảo','098 8XX 1063',N'Số 24,',7305,237,227,200),
    (64,4,N'Ngô Hà Thanh','098 8XX 1064',N'Số 27,',2481,273,257,234),
    (65,4,N'Dương Hải Đăng','038 6XX 1065',N'Căn 05, ngõ 69,',9407,101,86,79),
    (66,4,N'Mai Mai Trang','032 4XX 1066',N'Số 39,',21444,145,150,128),
    (67,4,N'Nguyễn Thị Thúy','038 0XX 1067',N'Số 42,',20989,260,248,220),
    (68,4,N'Vũ Bảo Ngọc','086 0XX 1068',N'Số 48,',6562,802,747,683),
    (69,4,N'Đặng Đức Thành','083 2XX 1069',N'Căn 09, ngõ 69,',16290,226,223,208),
    (70,4,N'Hà Văn Tiến','091 0XX 1070',N'Số 57,',8951,322,308,266),
    (71,4,N'Phan Thùy Dương','035 7XX 1071',N'Số 63,',2680,605,564,511),
    (72,4,N'Mai Công Vinh','038 1XX 1072',N'Số 69,',14463,243,200,198),
    (73,4,N'Tạ Tuấn Anh','032 6XX 1073',N'Căn 13, ngõ 69,',18068,240,194,197),
    (74,4,N'Lê Thanh Tùng','088 6XX 1074',N'Số 78,',21219,374,330,309),
    (75,4,N'Bùi Nhật Minh','093 5XX 1075',N'Số 84,',7745,85,59,52),
    (76,4,N'Dương Văn Sơn','090 0XX 1076',N'Số 87,',1875,230,197,201),
    (77,4,N'Đỗ Ngọc Hà','088 7XX 1077',N'Căn 17, ngõ 69,',7468,281,251,231),
    (78,4,N'Phạm Khánh Linh','032 7XX 1078',N'Số 99,',12549,125,112,102),
    (79,4,N'Hoàng Thanh Tùng','090 4XX 1079',N'Số 102,',22606,181,184,139),
    (80,4,N'Đỗ Nhật Minh','088 1XX 1080',N'Số 108,',17149,300,254,253),
    (81,5,N'Lê Thanh Quỳnh','096 7XX 1081',N'Căn 01, ngõ 75,',16527,911,847,735),
    (82,5,N'Đinh Thanh Hòa','091 2XX 1082',N'Số 19,',17336,164,155,152),
    (83,5,N'Bùi Thanh Bình','093 0XX 1083',N'Số 25,',12715,253,230,196),
    (84,5,N'Cao Huy Hoàng','098 4XX 1084',N'Số 28,',11083,558,509,458),
    (85,5,N'Đỗ Bảo Châu','090 1XX 1085',N'Căn 05, ngõ 75,',22552,211,217,188),
    (86,5,N'Đinh Khánh Linh','097 6XX 1086',N'Số 40,',16680,246,215,216),
    (87,5,N'Trần Đình Nam','086 1XX 1087',N'Số 43,',2180,307,273,250),
    (88,5,N'Đinh Đình Nam','035 8XX 1088',N'Số 49,',4375,81,78,48),
    (89,5,N'Tạ Thuỳ Linh','098 2XX 1089',N'Căn 09, ngõ 75,',1743,139,143,134),
    (90,5,N'Vũ Thế Anh','032 2XX 1090',N'Số 58,',14922,406,356,309),
    (91,5,N'Đỗ Tú Anh','097 2XX 1091',N'Số 64,',21585,101,111,85),
    (92,5,N'Phạm Thanh Hòa','098 8XX 1092',N'Số 70,',22868,191,179,147),
    (93,5,N'Ngô Minh Anh','032 0XX 1093',N'Căn 13, ngõ 75,',15665,288,262,237),
    (94,5,N'Ngô Thu Thảo','097 2XX 1094',N'Số 79,',23772,880,806,711),
    (95,5,N'Nguyễn Thanh Tùng','091 0XX 1095',N'Số 85,',13441,140,117,101),
    (96,5,N'Lê Thanh Hòa','032 0XX 1096',N'Số 88,',4410,362,313,291),
    (97,5,N'Phạm Thị Tâm','088 7XX 1097',N'Căn 17, ngõ 75,',13374,615,551,506),
    (98,5,N'Nguyễn Tuấn Minh','086 4XX 1098',N'Số 100,',7572,151,141,140),
    (99,5,N'Đỗ Huy Hoàng','088 5XX 1099',N'Số 103,',2585,119,110,97),
    (100,5,N'Lê Thu Hằng','093 1XX 1100',N'Số 109,',20930,380,343,329),
    (101,6,N'Trần Mai Trang','091 1XX 1101',N'Căn 01, ngõ 81,',5118,101,83,96),
    (102,6,N'Lương Mai Trang','097 7XX 1102',N'Số 20,',13849,177,148,138),
    (103,6,N'Trần Phương Thảo','093 5XX 1103',N'Số 26,',5494,331,311,273),
    (104,6,N'Lương Đức Thành','097 3XX 1104',N'Số 29,',6732,106,89,93),
    (105,6,N'Hoàng Thị Thúy','083 5XX 1105',N'Căn 05, ngõ 81,',5741,134,127,118),
    (106,6,N'Lê Tuấn Anh','097 6XX 1106',N'Số 41,',11824,363,317,280),
    (107,6,N'Đặng Tú Anh','038 4XX 1107',N'Số 44,',18195,786,726,651),
    (108,6,N'Dương Hồng Yến','096 7XX 1108',N'Số 50,',20395,229,214,179),
    (109,6,N'Lê Tuấn Minh','096 8XX 1109',N'Căn 09, ngõ 81,',24946,324,286,257),
    (110,6,N'Trần Hà My','086 7XX 1110',N'Số 59,',6687,618,558,500),
    (111,6,N'Mai Anh Tuấn','035 4XX 1111',N'Số 65,',12894,160,132,140),
    (112,6,N'Phan Thuỳ Linh','032 8XX 1112',N'Số 71,',11391,170,146,138),
    (113,6,N'Trần Minh Anh','097 0XX 1113',N'Căn 13, ngõ 81,',21958,276,242,209),
    (114,6,N'Cao Thanh Bình','098 9XX 1114',N'Số 80,',4762,84,79,86),
    (115,6,N'Hoàng Hà Thanh','096 3XX 1115',N'Số 86,',15450,229,203,191),
    (116,6,N'Lương Ngọc Hà','096 3XX 1116',N'Số 89,',9261,387,348,335),
    (117,6,N'Phạm Đức Hiếu','090 8XX 1117',N'Căn 17, ngõ 81,',5487,40,37,39),
    (118,6,N'Phạm Thuỳ Linh','088 9XX 1118',N'Số 101,',16638,239,219,185),
    (119,6,N'Lê Đức Thành','088 4XX 1119',N'Số 104,',23286,245,224,216),
    (120,6,N'Vũ Anh Quân','090 0XX 1120',N'Số 110,',6850,68,72,57);

DECLARE @CustomerIds table (Phone varchar(20) PRIMARY KEY, ID int);
IF EXISTS (SELECT 1 FROM dbo.KHACH_HANG k JOIN @Households h ON h.Phone = k.DienThoai)
    THROW 51013, N'Số điện thoại mô phỏng đã tồn tại ngoài bộ nạp.', 1;
INSERT dbo.KHACH_HANG (HoTen,DienThoai,DiaChiLienHe)
OUTPUT inserted.DienThoai, inserted.ID INTO @CustomerIds
SELECT h.CustomerName, h.Phone, CONCAT(h.Premise,N' ',r.Street,N', phường ',r.Ward,N', Hà Nội')
FROM @Households h JOIN @Routes r ON r.RouteNo = h.RouteNo;

DECLARE @PointIds table (CustomerID int PRIMARY KEY, ID int);
INSERT dbo.DIEM_SU_DUNG (CustomerID,RouteID,DiaChi)
OUTPUT inserted.CustomerID, inserted.ID INTO @PointIds
SELECT k.ID, t.ID, k.DiaChiLienHe FROM @Households h
JOIN @CustomerIds ids ON ids.Phone = h.Phone JOIN dbo.KHACH_HANG k ON k.ID = ids.ID
JOIN @Routes r ON r.RouteNo = h.RouteNo JOIN @RouteIds t ON t.Code = r.Code;

DECLARE @HouseIds table (Seq int PRIMARY KEY, PointID int, ContractCode varchar(30), MeterCode varchar(50));
INSERT @HouseIds
SELECT h.Seq, p.ID, CONCAT('CG26-HD-', RIGHT(CONCAT('000',h.Seq),3)), CONCAT('CG26-CT-', RIGHT(CONCAT('000',h.Seq),3))
FROM @Households h JOIN @CustomerIds k ON k.Phone = h.Phone JOIN @PointIds p ON p.CustomerID = k.ID;

DECLARE @ContractIds table (PointID int PRIMARY KEY, ID int);
DECLARE @MeterIds table (PointID int PRIMARY KEY, ID int);
INSERT dbo.HOP_DONG (MaHopDong,PointID,NhomGia,NgayHieuLuc)
OUTPUT inserted.PointID, inserted.ID INTO @ContractIds
SELECT ContractCode, PointID, 'SINH_HOAT', '20260801' FROM @HouseIds;
INSERT dbo.CONG_TO (PointID,Serial,NgayLap,ChiSoBanDau)
OUTPUT inserted.PointID, inserted.ID INTO @MeterIds
SELECT i.PointID, i.MeterCode, '20260801', h.InitialReading FROM @HouseIds i JOIN @Households h ON h.Seq = i.Seq;

DECLARE @Readings table (MeterID int, PeriodID int, ID int PRIMARY KEY);
INSERT dbo.CHI_SO_CONG_TO
    (MeterID,PeriodID,NguoiGhiID,NgayGhi,ChiSoDauKy,ChiSoCuoiKy,TrangThai,GhiChu,NguoiXuLyID,ThoiDiemXuLy,LyDoTraLai)
OUTPUT inserted.MeterID, inserted.PeriodID, inserted.ID INTO @Readings
SELECT m.ID, p.ID, @Reader, DATEADD(day,-(5 - h.Seq % 6),p.EndOn), usage.StartReading,
    usage.StartReading + usage.Consumption, state.Status,
    CASE WHEN p.MonthNo = 11 AND state.Status = 2 THEN N'Đã nhập số đọc từ ảnh công tơ lần đầu.' END,
    CASE WHEN state.Status <> 0 THEN @Clerk END,
    CASE WHEN state.Status <> 0 THEN DATEADD(hour,16,CAST(p.EndOn AS datetime2)) END,
    CASE WHEN state.Status = 2 THEN
        CASE h.Seq % 3 WHEN 0 THEN N'Ảnh mặt công tơ chưa rõ, cần đối chiếu lại.'
            WHEN 1 THEN N'Cần đối chiếu số serial trên ảnh.' ELSE N'Sản lượng biến động, cần kiểm tra lại số đọc.' END END
FROM @Households h JOIN @HouseIds i ON i.Seq = h.Seq JOIN @MeterIds m ON m.PointID = i.PointID
CROSS JOIN @Periods p
CROSS APPLY (VALUES ((h.Seq * 37) % 120)) slot(RankNo)
CROSS APPLY (VALUES (
    CASE p.MonthNo WHEN 9 THEN h.InitialReading WHEN 10 THEN h.InitialReading + h.UsageSep
        ELSE h.InitialReading + h.UsageSep + h.UsageOct END,
    CASE p.MonthNo WHEN 9 THEN h.UsageSep WHEN 10 THEN h.UsageOct ELSE h.UsageNov END
)) usage(StartReading,Consumption)
CROSS APPLY (VALUES (CASE WHEN p.MonthNo < 11 OR slot.RankNo < 108 THEN 1 WHEN slot.RankNo < 114 THEN 0 ELSE 2 END)) state(Status)
WHERE p.MonthNo < 11 OR slot.RankNo < 117;

DECLARE @Charges table (ReadingID int, PriceTierID int, Usage decimal(12,3), Rate decimal(12,2), Amount decimal(18,0));
INSERT @Charges
SELECT r.ID, g.ID, units.Usage, g.DonGia, ROUND(units.Usage * g.DonGia,0)
FROM @Readings q JOIN dbo.CHI_SO_CONG_TO r ON r.ID = q.ID JOIN @Periods p ON p.ID = r.PeriodID
JOIN @Tariffs v ON MONTH(v.StartOn) = p.MonthNo JOIN dbo.MUC_GIA g ON g.TariffID = v.ID
CROSS APPLY (VALUES (r.ChiSoCuoiKy-r.ChiSoDauKy)) total(Usage)
CROSS APPLY (VALUES (LEAST(total.Usage,COALESCE(g.MucDen,total.Usage))-g.MucTu)) units(Usage)
WHERE r.TrangThai = 1 AND units.Usage > 0;

DECLARE @Invoices table (ReadingID int PRIMARY KEY, ID int, PointID int, PeriodID int);
INSERT dbo.HOA_DON
    (ContractID,ReadingID,PointID,PeriodID,TariffID,NgayLap,ThueSuatApDung,TienTruocThue,TienThue,TongTien)
OUTPUT inserted.ReadingID, inserted.ID, inserted.PointID, inserted.PeriodID INTO @Invoices
SELECT h.ID, r.ID, m.PointID, p.ID, v.ID, DATEADD(hour,17,CAST(p.EndOn AS datetime2)),
    8, subtotal.Amount, tax.Amount, subtotal.Amount + tax.Amount
FROM @Readings q JOIN dbo.CHI_SO_CONG_TO r ON r.ID = q.ID JOIN @Periods p ON p.ID = r.PeriodID
JOIN @MeterIds m ON m.ID = r.MeterID JOIN @ContractIds h ON h.PointID = m.PointID
JOIN @Tariffs v ON MONTH(v.StartOn) = p.MonthNo
CROSS APPLY (SELECT COALESCE(SUM(Amount),0) FROM @Charges c WHERE c.ReadingID = r.ID) subtotal(Amount)
CROSS APPLY (VALUES (ROUND(subtotal.Amount * 0.08,0))) tax(Amount)
WHERE r.TrangThai = 1;

INSERT dbo.CHI_TIET_HOA_DON (InvoiceID,TariffLineID,SanLuong,DonGiaApDung,ThanhTien)
SELECT i.ID,c.PriceTierID,c.Usage,c.Rate,c.Amount FROM @Charges c JOIN @Invoices i ON i.ReadingID = c.ReadingID;

DECLARE @Manager int = (SELECT ID FROM dbo.NGUOI_DUNG WHERE TenDangNhap = 'quanly' AND VaiTro = 1);
IF @Manager IS NULL THROW 51014, N'Tài khoản quản lý không đúng vai trò.', 1;

-- The two approved records already contain their corrected reading and matching bill.
INSERT dbo.YEU_CAU_DIEU_CHINH
    (InvoiceID,ChiSoCu,ChiSoDeNghi,LyDo,NguoiYeuCauID,ThoiDiemYeuCau,TrangThai,NguoiDuyetID,ThoiDiemXuLy,LyDoTuChoi)
SELECT i.ID, r.ChiSoCuoiKy + CASE WHEN slot.RankNo < 2 THEN 8 ELSE 0 END,
    r.ChiSoCuoiKy + CASE WHEN slot.RankNo < 2 THEN 0 ELSE -7 END,
    CASE WHEN slot.RankNo < 2 THEN N'Đối chiếu ảnh gốc và sửa sai số khi nhập.'
        WHEN slot.RankNo < 4 THEN N'Khách hàng đề nghị kiểm tra số đọc cuối kỳ.'
        ELSE N'Cần đối chiếu lại ảnh chụp và chỉ số ghi nhận tại công tơ.' END,
    @Clerk, '2026-12-02T09:30:00', CASE WHEN slot.RankNo < 2 THEN 1 WHEN slot.RankNo < 4 THEN 2 ELSE 0 END,
    CASE WHEN slot.RankNo < 4 THEN @Manager END,
    CASE WHEN slot.RankNo < 4 THEN CONVERT(datetime2,'2026-12-03T14:00:00') END,
    CASE WHEN slot.RankNo IN (2,3) THEN N'Ảnh gốc và biên bản kiểm tra xác nhận chỉ số hiện tại.' END
FROM @Invoices i JOIN @HouseIds h ON h.PointID = i.PointID JOIN @Periods p ON p.ID = i.PeriodID
JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
CROSS APPLY (VALUES ((h.Seq * 37) % 120)) slot(RankNo)
WHERE p.MonthNo = 11 AND slot.RankNo < 6;

INSERT dbo.GIAO_DICH_THU (InvoiceID,NguoiThuID,NgayThu,SoTien,HinhThuc)
SELECT i.ID, @Cashier, DATEADD(hour,9+ h.Seq % 8,DATEADD(day,1 + h.Seq % 6,CAST(p.EndOn AS datetime2))),
    CASE WHEN slot.RankNo < thresholds.FullPayment THEN v.TongTien ELSE ROUND(v.TongTien * 0.40,0) END,
    CASE WHEN h.Seq % 4 = 0 THEN N'Tiền mặt' ELSE N'Chuyển khoản' END
FROM @Invoices i JOIN dbo.HOA_DON v ON v.ID = i.ID JOIN @HouseIds h ON h.PointID = i.PointID
JOIN @Periods p ON p.ID = i.PeriodID
CROSS APPLY (VALUES (((h.Seq * 37) + 17 * (p.MonthNo - 9)) % 120)) slot(RankNo)
CROSS APPLY (VALUES (
    CASE p.MonthNo WHEN 9 THEN 112 WHEN 10 THEN 105 ELSE 77 END,
    CASE p.MonthNo WHEN 9 THEN 117 WHEN 10 THEN 113 ELSE 96 END
)) thresholds(FullPayment,AnyPayment)
WHERE v.TongTien > 0 AND slot.RankNo < thresholds.AnyPayment
    AND NOT EXISTS (SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH a WHERE a.InvoiceID = i.ID AND a.TrangThai = 0)
    AND NOT EXISTS (SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH a WHERE a.InvoiceID = i.ID
        AND a.ThoiDiemXuLy >= DATEADD(day,1 + h.Seq % 6,CAST(p.EndOn AS datetime2)));

IF (SELECT COUNT(*) FROM @HouseIds) <> 120 OR (SELECT COUNT(*) FROM @Readings) <> 357
    OR (SELECT COUNT(*) FROM @Invoices) <> 348
    THROW 51015, N'Số bản ghi nạp khác số lượng dự kiến.', 1;

EXEC sys.sp_addextendedproperty @name=N'QuanLyDienCauGiay2026Seed', @value=1;
COMMIT;
GO
