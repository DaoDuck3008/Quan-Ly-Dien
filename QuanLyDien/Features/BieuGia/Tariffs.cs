using QuanLyDien.Data.Repositories;
using QuanLyDien.Domain;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Tariffs()
    {
        var page = new GridPage("Quản lý biểu giá điện",
            "mã biểu giá hoặc tên biểu giá",
            ["Mã", new("Tên biểu giá", Weight: 145), "Nhóm giá", new("Hiệu lực từ", "dd/MM/yyyy"),
                new("Đến ngày", "dd/MM/yyyy"), new("Trạng thái", Badge: true)],
            () => operations.Tariffs().Select(t =>
            {
                var today = DateTime.Today;
                var status = t.Start > today ? "Chờ hiệu lực" : t.End < today ? "Hết hiệu lực" : "Đang áp dụng";
                return new GridRow(t.Id, [t.Id, t.Name, t.Group.ToLabel(), t.Start, t.End, status],
                    new(t.Name, $"Biểu giá số {t.Id} · {t.Group.ToLabel()}", status, null,
                    [
                        new("Hiệu lực", [new("Từ ngày", Date(t.Start)), new("Đến ngày",
                            t.End is DateTime date ? Date(date) : "Chưa kết thúc")]),
                        new("Thuế", [new("Thuế suất", $"{t.Tax:0.##}%")]),
                        new("Đơn giá theo bậc", [], new(["Bậc", "Sản lượng (kWh)", "đ/kWh"],
                            t.Rates.Select(rate => new[]
                            {
                                rate.Level.ToString(),
                                rate.To is decimal upper
                                    ? $"{(rate.From > 0 ? ">" : "")}{rate.From:0.###}–{upper:0.###}"
                                    : $"Trên {rate.From:0.###}",
                                rate.Price.ToString("N0")
                            }).ToArray()))
                    ]),
                    [new("Chỉnh sửa", () => EditTariff(t))]);
            }),
            new GridAction("Tạo biểu giá", () => EditTariff(null), true));
        page.FilterColumn("Mọi trạng thái", 5);
        return page;
    }

    private void EditTariff(RatingPlan? tariff)
    {
        var group = tariff?.Group ?? TariffGroup.SinhHoat;
        var groupLabel = group.ToLabel();
        var fields = new List<Input> { new("Tên biểu giá", tariff?.Name ?? "Điện sinh hoạt"),
            new("Nhóm giá", groupLabel, [groupLabel]),
            new("Hiệu lực từ (dd/MM/yyyy)", tariff is null ? "" : Date(tariff.Start)),
            new("Hiệu lực đến (để trống nếu chưa xác định)", tariff?.End is DateTime end ? Date(end) : ""),
            new("Thuế suất (%)", (tariff?.Tax ?? 8).ToString("0.##")) };
        string[] ranges = ["0–100", ">100–200", ">200–400", ">400–700", "Trên 700"];
        for (int i = 0; i < ranges.Length; i++)
        {
            var rate = tariff?.Rates.FirstOrDefault(r => r.Level == i + 1);
            fields.Add(new($"Bậc {i + 1} • {ranges[i]} kWh (đ/kWh)", rate?.Price.ToString("0.##") ?? ""));
        }
        Edit(tariff is null ? "Tạo biểu giá điện" : "Chỉnh sửa biểu giá", fields.ToArray(), values =>
        {
            if (!ParseDate(values[2], out DateTime effective) || !TryDecimal(values[4], out decimal tax))
                return "Nhập ngày hiệu lực và thuế suất hợp lệ.";
            DateTime? last = null;
            if (values[3].Length > 0)
            {
                if (!ParseDate(values[3], out DateTime value)) return "Ngày kết thúc phải có dạng dd/MM/yyyy.";
                last = value;
            }
            var rates = new decimal[5];
            for (int i = 0; i < rates.Length; i++)
                if (!TryDecimal(values[i + 5], out rates[i])) return "Nhập đơn giá hợp lệ cho cả 5 bậc.";
            operations.SaveTariff(tariff?.Id, values[0], group, effective, last, tax, rates);
            return null;
        });
    }
}
