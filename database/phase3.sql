USE [QuanLyDien];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF USER_ID(N'quanlydien_app') IS NULL
    THROW 51200, N'Chưa cấu hình tài khoản SQL cho ứng dụng.', 1;
GO

CREATE OR ALTER VIEW dbo.V_KY_CONG_TO
AS
SELECT p.ID AS PeriodID, p.Nam, p.Thang, p.NgayBatDauGhi, p.NgayKetThucGhi,
    c.ID AS MeterID, c.Serial, c.ChiSoBanDau, d.ID AS PointID, d.DiaChi,
    t.ID AS RouteID, CONCAT(t.MaTuyen, N' · ', t.TenTuyen) AS Tuyen, k.HoTen,
    h.ID AS ContractID, h.NhomGia, r.ID AS ReadingID
FROM dbo.KY_GHI_DIEN p
JOIN dbo.CONG_TO c ON c.NgayLap <= p.NgayKetThucGhi
JOIN dbo.DIEM_SU_DUNG d ON d.ID = c.PointID
JOIN dbo.KHACH_HANG k ON k.ID = d.CustomerID
JOIN dbo.TUYEN_GHI_DIEN t ON t.ID = d.RouteID
LEFT JOIN dbo.CHI_SO_CONG_TO r ON r.PeriodID = p.ID AND r.MeterID = c.ID
OUTER APPLY (
    SELECT TOP (1) hd.ID, hd.NhomGia FROM dbo.HOP_DONG hd
    WHERE hd.PointID = d.ID AND hd.NgayHieuLuc <= p.NgayKetThucGhi
      AND (hd.NgayKetThuc IS NULL OR hd.NgayKetThuc >= p.NgayKetThucGhi)
    ORDER BY hd.NgayHieuLuc DESC, hd.ID DESC
) h
WHERE r.ID IS NOT NULL OR (d.HoatDong = 1 AND h.ID IS NOT NULL
    AND (c.NgayThao IS NULL OR c.NgayThao > p.NgayKetThucGhi));
GO

CREATE OR ALTER PROCEDURE dbo.QLD_GhiChiSo
    @user int, @period int, @meter int, @expectedReading int = NULL, @end decimal(12,3), @note nvarchar(250)
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0
        THROW 51223, N'Thao tác cần chạy trong một giao dịch.', 1;
    DECLARE @periodEnd date, @initial decimal(12,3), @reading int, @status tinyint;
    SELECT @periodEnd = v.NgayKetThucGhi, @initial = v.ChiSoBanDau
    FROM dbo.V_KY_CONG_TO v
    JOIN dbo.NGUOI_DUNG u ON u.ID = @user AND u.HoatDong = 1
    WHERE v.PeriodID = @period AND v.MeterID = @meter
      AND (u.VaiTro = 5 OR (u.VaiTro = 2 AND EXISTS (
          SELECT 1 FROM dbo.PHAN_CONG_TUYEN a
          WHERE a.PeriodID = v.PeriodID AND a.RouteID = v.RouteID AND a.NguoiDuocGiaoID = u.ID)));
    IF @periodEnd IS NULL
        THROW 51201, N'Công tơ không thuộc tuyến được giao trong kỳ này.', 1;

    IF EXISTS (
        SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH a
        JOIN dbo.HOA_DON i ON i.ID = a.InvoiceID
        JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID
        JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
        WHERE r.MeterID = @meter AND a.TrangThai = 0 AND p.NgayKetThucGhi < @periodEnd
    )
        THROW 51224, N'Kỳ trước đang chờ duyệt điều chỉnh. Xử lý yêu cầu trước khi ghi kỳ tiếp theo.', 1;

    SELECT @reading = ID, @status = TrangThai FROM dbo.CHI_SO_CONG_TO WITH (UPDLOCK, HOLDLOCK)
    WHERE MeterID = @meter AND PeriodID = @period;
    IF ISNULL(@reading, 0) <> ISNULL(@expectedReading, 0) OR (@reading IS NOT NULL AND @status <> 2)
        THROW 51202, N'Chỉ số đã đổi trạng thái. Làm mới danh sách rồi thử lại.', 1;

    IF EXISTS (
        SELECT 1 FROM dbo.CHI_SO_CONG_TO r
        JOIN dbo.KY_GHI_DIEN p ON p.ID = r.PeriodID
        WHERE r.MeterID = @meter AND (p.NgayKetThucGhi > @periodEnd
            OR (p.NgayKetThucGhi < @periodEnd AND r.TrangThai <> 1))
    )
        THROW 51203, N'Công tơ có chỉ số kỳ sau hoặc còn chỉ số kỳ trước chưa xác nhận.', 1;

    DECLARE @start decimal(12,3);
    SELECT TOP (1) @start = r.ChiSoCuoiKy
    FROM dbo.CHI_SO_CONG_TO r JOIN dbo.KY_GHI_DIEN p ON p.ID = r.PeriodID
    WHERE r.MeterID = @meter AND p.NgayKetThucGhi < @periodEnd AND r.TrangThai = 1
    ORDER BY p.NgayKetThucGhi DESC;
    SET @start = COALESCE(@start, @initial);
    IF @end < @start
        THROW 51204, N'Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ.', 1;

    IF @reading IS NULL
        INSERT dbo.CHI_SO_CONG_TO (MeterID, PeriodID, NguoiGhiID, NgayGhi, ChiSoDauKy, ChiSoCuoiKy, GhiChu)
        VALUES (@meter, @period, @user, CAST(SYSDATETIME() AS date), @start, @end, NULLIF(@note, N''));
    ELSE
        UPDATE dbo.CHI_SO_CONG_TO SET NguoiGhiID = @user, NgayGhi = CAST(SYSDATETIME() AS date),
            ChiSoDauKy = @start, ChiSoCuoiKy = @end, GhiChu = NULLIF(@note, N''), TrangThai = 0,
            NguoiXuLyID = NULL, ThoiDiemXuLy = NULL, LyDoTraLai = NULL WHERE ID = @reading;
END;
GO

-- Internal procedure. The caller holds the invoice lock and owns the transaction.
CREATE OR ALTER PROCEDURE dbo.QLD_TinhTienHoaDon @invoice int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @tariff int, @usage decimal(12,3), @taxRate decimal(5,2);
    SELECT @tariff = i.TariffID, @usage = r.ChiSoCuoiKy - r.ChiSoDauKy, @taxRate = i.ThueSuatApDung
    FROM dbo.HOA_DON i JOIN dbo.CHI_SO_CONG_TO r ON r.ID = i.ReadingID WHERE i.ID = @invoice;

    IF (SELECT COUNT(*) FROM dbo.MUC_GIA WHERE TariffID = @tariff) <> 5
        OR EXISTS (
            SELECT 1 FROM (
                SELECT Bac, MucTu, MucDen, ROW_NUMBER() OVER (ORDER BY Bac) AS ThuTu,
                    LAG(MucDen) OVER (ORDER BY Bac) AS DenBacTruoc
                FROM dbo.MUC_GIA WHERE TariffID = @tariff
            ) rates
            WHERE Bac <> ThuTu OR (Bac = 1 AND MucTu <> 0)
                OR (Bac > 1 AND (DenBacTruoc IS NULL OR MucTu <> DenBacTruoc))
                OR (Bac = 5 AND MucDen IS NOT NULL)
        )
        THROW 51205, N'Biểu giá chưa có đủ 5 bậc liên tục. Kiểm tra cấu hình biểu giá.', 1;

    DELETE dbo.CHI_TIET_HOA_DON WHERE InvoiceID = @invoice;
    INSERT dbo.CHI_TIET_HOA_DON (InvoiceID, TariffLineID, SanLuong, DonGiaApDung, ThanhTien)
    SELECT @invoice, g.ID, units.SanLuong, g.DonGia, ROUND(units.SanLuong * g.DonGia, 0)
    FROM dbo.MUC_GIA g
    CROSS APPLY (VALUES ((CASE WHEN @usage > g.MucDen THEN g.MucDen ELSE @usage END) - g.MucTu)) units(SanLuong)
    WHERE g.TariffID = @tariff AND units.SanLuong > 0;

    DECLARE @subtotal decimal(18,0) = (
        SELECT COALESCE(SUM(ThanhTien), 0) FROM dbo.CHI_TIET_HOA_DON WHERE InvoiceID = @invoice
    );
    DECLARE @tax decimal(18,0) = ROUND(@subtotal * @taxRate / 100, 0);
    UPDATE dbo.HOA_DON SET TienTruocThue = @subtotal, TienThue = @tax, TongTien = @subtotal + @tax
    WHERE ID = @invoice;
END;
GO

CREATE OR ALTER PROCEDURE dbo.QLD_XuLyChiSo
    @user int, @reading int, @expectedEnd decimal(12,3), @approve bit, @reason nvarchar(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0
        THROW 51223, N'Thao tác cần chạy trong một giao dịch.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE ID = @user AND VaiTro IN (3,5) AND HoatDong = 1)
        THROW 51206, N'Chỉ nhân viên nghiệp vụ được xử lý chỉ số.', 1;

    DECLARE @period int, @meter int;
    SELECT @period = PeriodID, @meter = MeterID FROM dbo.CHI_SO_CONG_TO WITH (UPDLOCK, HOLDLOCK)
    WHERE ID = @reading AND TrangThai = 0 AND ChiSoCuoiKy = @expectedEnd;
    IF @period IS NULL
        THROW 51202, N'Chỉ số đã thay đổi. Làm mới danh sách rồi thử lại.', 1;

    IF @approve = 0
    BEGIN
        IF NULLIF(LTRIM(RTRIM(@reason)), N'') IS NULL
            THROW 51207, N'Nhập lý do trả lại chỉ số.', 1;
        UPDATE dbo.CHI_SO_CONG_TO SET TrangThai = 2, NguoiXuLyID = @user,
            ThoiDiemXuLy = SYSDATETIME(), LyDoTraLai = @reason WHERE ID = @reading;
        RETURN;
    END;

    DECLARE @point int, @contract int, @group varchar(20), @asOf date, @tariff int, @tax decimal(5,2);
    SELECT @point = PointID, @contract = ContractID, @group = NhomGia, @asOf = NgayKetThucGhi
    FROM dbo.V_KY_CONG_TO WHERE MeterID = @meter AND PeriodID = @period;
    IF @contract IS NULL
        THROW 51208, N'Điểm sử dụng chưa có hợp đồng hiệu lực vào ngày kết thúc kỳ ghi.', 1;
    SELECT TOP (1) @tariff = ID, @tax = ThueSuat FROM dbo.PHIEN_BAN_GIA
    WHERE NhomGia = @group AND TuNgay <= @asOf AND (DenNgay IS NULL OR DenNgay >= @asOf)
    ORDER BY TuNgay DESC, ID DESC;
    IF @tariff IS NULL
        THROW 51209, N'Chưa có biểu giá đúng nhóm và còn hiệu lực vào ngày kết thúc kỳ ghi.', 1;
    IF EXISTS (SELECT 1 FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE PointID = @point AND PeriodID = @period)
        THROW 51210, N'Điểm sử dụng đã có hóa đơn trong kỳ ghi này.', 1;

    INSERT dbo.HOA_DON (ContractID, ReadingID, PointID, PeriodID, TariffID, NgayLap,
        ThueSuatApDung, TienTruocThue, TienThue, TongTien)
    VALUES (@contract, @reading, @point, @period, @tariff, SYSDATETIME(), @tax, 0, 0, 0);
    DECLARE @invoice int = SCOPE_IDENTITY();
    EXEC dbo.QLD_TinhTienHoaDon @invoice;
    UPDATE dbo.CHI_SO_CONG_TO SET TrangThai = 1, NguoiXuLyID = @user,
        ThoiDiemXuLy = SYSDATETIME(), LyDoTraLai = NULL WHERE ID = @reading;
END;
GO

CREATE OR ALTER PROCEDURE dbo.QLD_ThuTien
    @user int, @invoice int, @amount decimal(18,0), @method nvarchar(30)
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0
        THROW 51223, N'Thao tác cần chạy trong một giao dịch.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE ID = @user AND VaiTro IN (4,5) AND HoatDong = 1)
        THROW 51211, N'Chỉ thu ngân được ghi nhận thanh toán.', 1;
    DECLARE @total decimal(18,0);
    SELECT @total = TongTien FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE ID = @invoice;
    IF @total IS NULL
        THROW 51212, N'Không tìm thấy hóa đơn.', 1;
    IF EXISTS (SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH WHERE InvoiceID = @invoice AND TrangThai = 0)
        THROW 51213, N'Hóa đơn đang chờ duyệt điều chỉnh.', 1;
    DECLARE @paid decimal(18,0) = (
        SELECT COALESCE(SUM(SoTien), 0) FROM dbo.GIAO_DICH_THU WHERE InvoiceID = @invoice
    );
    IF @amount <= 0 OR @amount <> @total - @paid
        THROW 51214, N'Phải thanh toán toàn bộ số còn phải thu trong một lần. Làm mới hóa đơn nếu số tiền đã thay đổi.', 1;
    INSERT dbo.GIAO_DICH_THU (InvoiceID, NguoiThuID, NgayThu, SoTien, HinhThuc)
    VALUES (@invoice, @user, SYSDATETIME(), @amount, @method);
END;
GO

CREATE OR ALTER PROCEDURE dbo.QLD_KiemTraDieuChinh @invoice int
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.GIAO_DICH_THU WHERE InvoiceID = @invoice)
        THROW 51215, N'Hóa đơn đã phát sinh khoản thu.', 1;
    IF EXISTS (
        SELECT 1 FROM dbo.HOA_DON i
        JOIN dbo.CHI_SO_CONG_TO original ON original.ID = i.ReadingID
        JOIN dbo.KY_GHI_DIEN firstPeriod ON firstPeriod.ID = i.PeriodID
        JOIN dbo.CHI_SO_CONG_TO later ON later.MeterID = original.MeterID
        JOIN dbo.KY_GHI_DIEN laterPeriod ON laterPeriod.ID = later.PeriodID
        WHERE i.ID = @invoice AND laterPeriod.NgayKetThucGhi > firstPeriod.NgayKetThucGhi
    )
        THROW 51216, N'Công tơ đã có chỉ số ở kỳ sau.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.QLD_YeuCauDieuChinh
    @user int, @invoice int, @expectedEnd decimal(12,3), @proposed decimal(12,3), @reason nvarchar(500)
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0
        THROW 51223, N'Thao tác cần chạy trong một giao dịch.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE ID = @user AND VaiTro IN (3,5) AND HoatDong = 1)
        THROW 51217, N'Chỉ nhân viên nghiệp vụ được gửi yêu cầu điều chỉnh.', 1;
    DECLARE @reading int, @start decimal(12,3), @current decimal(12,3);
    SELECT @reading = ReadingID FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE ID = @invoice;
    IF @reading IS NULL
        THROW 51212, N'Không tìm thấy hóa đơn.', 1;
    EXEC dbo.QLD_KiemTraDieuChinh @invoice;
    IF EXISTS (SELECT 1 FROM dbo.YEU_CAU_DIEU_CHINH WHERE InvoiceID = @invoice AND TrangThai = 0)
        THROW 51213, N'Hóa đơn đang chờ duyệt điều chỉnh.', 1;
    SELECT @start = ChiSoDauKy, @current = ChiSoCuoiKy FROM dbo.CHI_SO_CONG_TO WHERE ID = @reading;
    IF @current <> @expectedEnd OR @proposed < @start OR @proposed = @current
        THROW 51218, N'Chỉ số đã thay đổi hoặc chỉ số đề nghị không hợp lệ.', 1;
    IF NULLIF(LTRIM(RTRIM(@reason)), N'') IS NULL
        THROW 51219, N'Nhập lý do điều chỉnh.', 1;
    INSERT dbo.YEU_CAU_DIEU_CHINH
        (InvoiceID, ChiSoCu, ChiSoDeNghi, LyDo, NguoiYeuCauID, ThoiDiemYeuCau)
    VALUES (@invoice, @current, @proposed, @reason, @user, SYSDATETIME());
END;
GO

CREATE OR ALTER PROCEDURE dbo.QLD_DuyetDieuChinh
    @user int, @request int, @invoice int, @approve bit, @reason nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @@TRANCOUNT = 0
        THROW 51223, N'Thao tác cần chạy trong một giao dịch.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.NGUOI_DUNG WHERE ID = @user AND VaiTro IN (1,5) AND HoatDong = 1)
        THROW 51220, N'Chỉ quản lý chi nhánh được xử lý yêu cầu điều chỉnh.', 1;
    DECLARE @reading int, @previous decimal(12,3), @proposed decimal(12,3);
    SELECT @reading = ReadingID FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE ID = @invoice;
    SELECT @previous = ChiSoCu, @proposed = ChiSoDeNghi FROM dbo.YEU_CAU_DIEU_CHINH WITH (UPDLOCK, HOLDLOCK)
    WHERE ID = @request AND InvoiceID = @invoice AND TrangThai = 0;
    IF @reading IS NULL OR @proposed IS NULL
        THROW 51221, N'Yêu cầu đã đổi trạng thái. Làm mới danh sách rồi thử lại.', 1;
    IF @approve = 1
    BEGIN
        EXEC dbo.QLD_KiemTraDieuChinh @invoice;
        UPDATE dbo.CHI_SO_CONG_TO SET ChiSoCuoiKy = @proposed
        WHERE ID = @reading AND ChiSoCuoiKy = @previous AND @proposed >= ChiSoDauKy;
        IF @@ROWCOUNT = 0
            THROW 51218, N'Chỉ số đã thay đổi hoặc chỉ số đề nghị không hợp lệ.', 1;
        EXEC dbo.QLD_TinhTienHoaDon @invoice;
    END
    ELSE IF NULLIF(LTRIM(RTRIM(@reason)), N'') IS NULL
        THROW 51222, N'Nhập lý do từ chối điều chỉnh.', 1;

    UPDATE dbo.YEU_CAU_DIEU_CHINH SET TrangThai = CASE WHEN @approve = 1 THEN 1 ELSE 2 END,
        NguoiDuyetID = @user, ThoiDiemXuLy = SYSDATETIME(), LyDoTuChoi = @reason WHERE ID = @request;
END;
GO

GRANT SELECT ON dbo.V_KY_CONG_TO TO [quanlydien_app];
GRANT SELECT ON dbo.CHI_SO_CONG_TO TO [quanlydien_app];
GRANT SELECT ON dbo.CHI_TIET_HOA_DON TO [quanlydien_app];
GRANT SELECT ON dbo.GIAO_DICH_THU TO [quanlydien_app];
GRANT SELECT ON dbo.YEU_CAU_DIEU_CHINH TO [quanlydien_app];
GRANT EXECUTE ON dbo.QLD_GhiChiSo TO [quanlydien_app];
GRANT EXECUTE ON dbo.QLD_XuLyChiSo TO [quanlydien_app];
GRANT EXECUTE ON dbo.QLD_ThuTien TO [quanlydien_app];
GRANT EXECUTE ON dbo.QLD_YeuCauDieuChinh TO [quanlydien_app];
GRANT EXECUTE ON dbo.QLD_DuyetDieuChinh TO [quanlydien_app];
COMMIT;
GO
