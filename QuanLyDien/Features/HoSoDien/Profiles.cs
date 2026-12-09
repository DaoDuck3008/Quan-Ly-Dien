using QuanLyDien.Data.Repositories;
using QuanLyDien.Domain;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Customers()
    {
        var page = new GridPage("Hồ sơ sử dụng điện",
            "mã khách hàng, mã hợp đồng, mã công tơ",
            ["Điểm sử dụng", new("Họ tên", Weight: 140), "Địa chỉ", "Tuyến", "Hợp đồng", "Công tơ", new("Trạng thái", Weight: 135, Badge: true)],
            () => operations.Profiles().Select(c =>
            {
                var status = c.Active ? "Đang hoạt động" : "Ngừng hoạt động";
                return new GridRow(c.PointId, [c.PointId, c.Name, c.Address, c.Route, c.Contract, c.Meter, status],
                    new(c.Name, $"Điểm sử dụng số {c.PointId}", status, null,
                    [
                        new("Khách hàng", [new("Mã khách hàng", c.CustomerCode), new("Họ tên", c.Name), new("Điện thoại", c.Phone),
                            new("Số định danh", c.Extra?.IdNumber), new("Hộ chiếu", c.Extra?.Passport),
                            new("Tài khoản", c.Extra?.BankAccount is null ? null : $"{c.Extra.BankAccount} · {c.Extra.Bank}")]),
                        new("Điểm sử dụng", [new("Địa chỉ", c.Address), new("Tuyến", c.Route)]),
                        new("Hợp đồng", [new("Mã hợp đồng", c.Contract), new("Nhóm giá", c.Group?.ToLabel())]),
                        new("Công tơ", [new("Serial", c.Meter), new("Chỉ số ban đầu",
                            c.InitialReading is decimal reading ? $"{reading:0.###} kWh" : null)])
                    ]),
                    operations.CanEditProfiles
                        ? [new("Chỉnh sửa", () => EditCustomer(c)),
                           c.Active ? new GridAction("Ngừng cấp điện", () => SetActive(c, false)) : new GridAction("Mở lại cấp điện", () => SetActive(c, true))]
                        : [],
                    [new(c.RouteId, c.Route)]);
            }),
            operations.CanEditProfiles ? [new("Tạo hồ sơ", () => EditCustomer(null), true)] : []);
        page.FilterRoutes();
        page.FilterColumn("Mọi trạng thái", 6);
        return page;
    }

    private void SetActive(ElectricProfile profile, bool active)
    {
        var question = active
            ? $"Mở lại cấp điện cho {profile.Name} (điểm số {profile.PointId})? Điểm này sẽ có trong các kỳ ghi điện tiếp theo."
            : $"Ngừng cấp điện cho {profile.Name} (điểm số {profile.PointId})? Điểm này sẽ không còn trong các kỳ ghi điện sau. Lịch sử chỉ số và hóa đơn vẫn được giữ.";
        if (!Confirm(question)) return;
        RunBusinessAction(() => operations.SetProfileActive(profile, active));
    }

    private static string? Blank(string value) => value.Length == 0 ? null : value;

    private void EditCustomer(ElectricProfile? customer)
    {
        var routes = operations.Routes();
        if (customer is not null && routes.All(r => r.Id != customer.RouteId))
            routes.Insert(0, new(customer.RouteId, customer.Route));
        if (routes.Count == 0)
        {
            Notice("Chưa có tuyến ghi điện đang hoạt động.");
            return;
        }
        var fields = new List<Input> { new("Họ tên", customer?.Name ?? ""), new("Địa chỉ sử dụng điện", customer?.Address ?? ""),
            new("Số điện thoại (không bắt buộc)", customer?.Phone ?? ""),
            new("Tuyến ghi điện", customer?.Route ?? "", routes.Select(r => r.Label).ToArray(), RequireSelection: true) };
        var extra = customer?.Extra;
        const TariffGroup group = TariffGroup.SinhHoat;
        var groupLabel = group.ToLabel();
        if (customer is null)
            fields.AddRange([new("Mã hợp đồng"), new("Nhóm giá", groupLabel, [groupLabel]), new("Serial công tơ"),
                new("Chỉ số ban đầu (kWh)", "0"), new("Ngày hiệu lực và lắp đặt (dd/MM/yyyy)", Date(DateTime.Today))]);
        int extraAt = fields.Count;
        fields.AddRange([new("Số định danh / CCCD (12 số, không bắt buộc)", extra?.IdNumber ?? ""),
            new("Số hộ chiếu (không bắt buộc)", extra?.Passport ?? ""),
            new("Số tài khoản ngân hàng (không bắt buộc)", extra?.BankAccount ?? ""),
            new("Ngân hàng", extra?.Bank ?? "")]);
        Edit(customer is null ? "Tạo hồ sơ" : "Chỉnh sửa hồ sơ", fields.ToArray(), values =>
        {
            decimal initial = 0;
            DateTime effective = default;
            if (customer is null && (!TryDecimal(values[7], out initial) || !ParseDate(values[8], out effective)))
                return "Kiểm tra chỉ số ban đầu và ngày hiệu lực.";
            operations.SaveProfile(customer?.PointId, values[0], values[1], values[2].Length == 0 ? null : values[2],
                routes.Single(r => r.Label == values[3]).Id, customer is null ? values[4] : "",
                group, customer is null ? values[6] : "", initial, effective,
                new(Blank(values[extraAt]), Blank(values[extraAt + 1]), Blank(values[extraAt + 2]), Blank(values[extraAt + 3])));
            return null;
        });
    }
}
