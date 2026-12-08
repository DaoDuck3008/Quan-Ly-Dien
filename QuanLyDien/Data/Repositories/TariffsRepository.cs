using QuanLyDien.Domain;

namespace QuanLyDien.Data.Repositories;

partial class OperationsRepository
{
    internal List<RatingPlan> Tariffs()
    {
        var rows = Query("""
            SELECT v.ID, v.TenBieuGia, v.NhomGia, v.TuNgay, v.DenNgay, v.ThueSuat,
                g.Bac, g.MucTu, g.MucDen, g.DonGia
            FROM dbo.PHIEN_BAN_GIA v LEFT JOIN dbo.MUC_GIA g ON g.TariffID = v.ID
            ORDER BY v.TuNgay DESC, v.ID DESC, g.Bac
            """, r => (Plan: new RatingPlan(r.GetInt32(0), r.GetString(1), TariffGroupMapping.FromCode(r.GetString(2)),
                r.GetDateTime(3), r.IsDBNull(4) ? null : r.GetDateTime(4), r.GetDecimal(5), []),
                Rate: r.IsDBNull(6) ? null : new TariffRate(r.GetByte(6), r.GetDecimal(7),
                    r.IsDBNull(8) ? null : r.GetDecimal(8), r.GetDecimal(9))));
        return rows.GroupBy(r => r.Plan.Id).Select(group =>
        {
            var plan = group.First().Plan;
            plan.Rates.AddRange(group.Select(r => r.Rate).OfType<TariffRate>());
            return plan;
        }).ToList();
    }

    internal void SaveTariff(int? id, string name, TariffGroup group, DateTime start, DateTime? end, decimal tax, decimal[] rates)
        => Write("""
        IF @id IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE TariffID = @id)
            THROW 51108, N'Biểu giá đã dùng để lập hóa đơn. Vui lòng tạo phiên bản mới.', 1;

        -- A successor may close an open-ended predecessor while retaining its rates.
        IF @id IS NULL
        BEGIN
            DECLARE @openId int;
            SELECT TOP (1) @openId = ID FROM dbo.PHIEN_BAN_GIA WITH (UPDLOCK, HOLDLOCK)
            WHERE NhomGia = @group AND TuNgay < @start AND DenNgay IS NULL ORDER BY TuNgay DESC;
            IF @openId IS NOT NULL AND EXISTS (
                SELECT 1 FROM dbo.HOA_DON i JOIN dbo.KY_GHI_DIEN p ON p.ID = i.PeriodID
                WHERE i.TariffID = @openId AND p.NgayKetThucGhi >= @start
            )
                THROW 51109, N'Ngày hiệu lực mới ảnh hưởng hóa đơn đã lập.', 1;
            UPDATE dbo.PHIEN_BAN_GIA SET DenNgay = DATEADD(day, -1, @start) WHERE ID = @openId;
        END;

        IF EXISTS (SELECT 1 FROM dbo.PHIEN_BAN_GIA WITH (UPDLOCK, HOLDLOCK)
            WHERE NhomGia = @group AND (@id IS NULL OR ID <> @id)
              AND (@end IS NULL OR TuNgay <= @end) AND (DenNgay IS NULL OR DenNgay >= @start))
            THROW 51110, N'Khoảng hiệu lực trùng biểu giá hiện có cùng nhóm.', 1;

        DECLARE @tariff int = @id;
        IF @id IS NULL
        BEGIN
            INSERT dbo.PHIEN_BAN_GIA (TenBieuGia, NhomGia, TuNgay, DenNgay, ThueSuat)
            VALUES (@name, @group, @start, @end, @tax);
            SET @tariff = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.PHIEN_BAN_GIA SET TenBieuGia = @name, NhomGia = @group, TuNgay = @start,
                DenNgay = @end, ThueSuat = @tax WHERE ID = @id;
            IF @@ROWCOUNT = 0 THROW 51111, N'Biểu giá không còn tồn tại.', 1;
            DELETE FROM dbo.MUC_GIA WHERE TariffID = @id;
        END;
        INSERT dbo.MUC_GIA (TariffID, Bac, MucTu, MucDen, DonGia) VALUES
        (@tariff, 1, 0, 100, @r1), (@tariff, 2, 100, 200, @r2), (@tariff, 3, 200, 400, @r3),
        (@tariff, 4, 400, 700, @r4), (@tariff, 5, 700, NULL, @r5);
        """, ("@id", id), ("@name", name), ("@group", group.ToCode()), ("@start", start), ("@end", end),
            ("@tax", tax), ("@r1", rates[0]), ("@r2", rates[1]), ("@r3", rates[2]),
            ("@r4", rates[3]), ("@r5", rates[4]));
}
