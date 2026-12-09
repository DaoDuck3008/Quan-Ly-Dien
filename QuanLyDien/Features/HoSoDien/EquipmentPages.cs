using QuanLyDien.Domain;
using QuanLyDien.Ui;

namespace QuanLyDien.Forms;

partial class FeaturePages
{
    internal GridPage Meters()
    {
        var page = new GridPage("Danh sách công tơ",
            "mã công tơ, khách hàng, mã tuyến",
            [new("Mã công tơ", Weight: 140), new("Khách hàng", Weight: 165), new("Tuyến", Weight: 155),
                new("Ngày lắp", "dd/MM/yyyy"), new("Ngày tháo", "dd/MM/yyyy"), new("Chỉ số ban đầu", Weight: 130)],
            () => operations.Meters().Select(m => new GridRow(m.Id,
                [m.Code, m.Customer, m.Route.Label, m.Installed, m.Removed, m.InitialReading],
                new(m.Code, m.Customer, "", new("Chỉ số ban đầu", Counts(m.InitialReading)),
                    [new("Thông tin công tơ", [new("Địa chỉ", m.Address), new("Tuyến", m.Route.Label),
                        new("Ngày lắp", Date(m.Installed)), new("Ngày tháo", m.Removed is DateTime removed ? Date(removed) : null)])]),
                [], [new(m.Route.Id, m.Route.Label)])));
        page.FilterRoutes();
        return page;
    }

    internal GridPage Contracts()
    {
        var page = new GridPage("Danh sách hợp đồng",
            "mã hợp đồng, khách hàng, mã tuyến",
            [new("Mã hợp đồng", Weight: 145), new("Khách hàng", Weight: 165), new("Tuyến", Weight: 155),
                new("Ngày hiệu lực", "dd/MM/yyyy", 125), new("Ngày kết thúc", "dd/MM/yyyy", 125), "Nhóm giá"],
            () => operations.Contracts().Select(h => new GridRow(h.Id,
                [h.Code, h.Customer, h.Route.Label, h.Effective, h.End, h.Group.ToLabel()],
                new(h.Code, h.Customer, "", null,
                    [new("Thông tin hợp đồng", [new("Địa chỉ", h.Address), new("Tuyến", h.Route.Label),
                        new("Ngày hiệu lực", Date(h.Effective)), new("Ngày kết thúc", h.End is DateTime end ? Date(end) : null),
                        new("Nhóm giá", h.Group.ToLabel())])]),
                [], [new(h.Route.Id, h.Route.Label)])));
        page.FilterRoutes();
        return page;
    }
}
