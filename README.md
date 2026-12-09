# Quản lý điện sinh hoạt

Ứng dụng WinForms dùng SQL Server để quản lý hồ sơ sử dụng điện, ghi chỉ số công tơ, tính tiền điện theo bậc, thu tiền và lập báo cáo cuối kỳ.

## Yêu cầu

- Máy Windows cài **.NET 10 SDK**. Có thể dùng Visual Studio với workload **.NET desktop development** để mở và chạy solution.
- **Docker Desktop** đã khởi động, dùng Linux containers.
- Cổng **14333** trên máy còn trống, hoặc đang được dùng bởi chính container SQL Server của dự án.

## Cài đặt lần đầu

Mở terminal, clone repo rồi chuyển vào thư mục dự án.

```powershell
git clone https://github.com/DaoDuck3008/Quan-Ly-Dien.git
cd Quan-Ly-Dien
```

Chạy hai lệnh sau từ thư mục chứa `QuanLyDien.slnx`.

```shell
docker compose up -d
docker compose run --rm schema
```

Service `schema` đợi SQL Server sẵn sàng, tạo bảng, nạp 120 hộ Cầu Giấy và cấp quyền cho ứng dụng. Khi lệnh kết thúc thành công, WinForms tự kết nối tới SQL Server ở cổng 14333 với tài khoản SQL `quanlydien_app` và mật khẩu `123456`.

Nếu dùng lại Docker volume đã khởi tạo với mật khẩu `sa` khác, đặt biến `MSSQL_SA_PASSWORD` theo mật khẩu hiện có. Ứng dụng vẫn ưu tiên cấu hình kết nối tùy chỉnh nếu máy đã có.

## Chạy và đăng nhập

Từ thư mục gốc, chạy lệnh dưới đây hoặc mở `QuanLyDien.slnx` trong Visual Studio và nhấn **F5**.

```powershell
dotnet run --project .\QuanLyDien\QuanLyDien.csproj
```

Bốn tài khoản mẫu dùng chung mật khẩu ứng dụng **`123456`**.

| Tài khoản | Vai trò | Màn hình để chạy thử |
| --- | --- | --- |
| `quanly` | Quản lý chi nhánh | Biểu giá, kỳ ghi, phân công tuyến, duyệt điều chỉnh và báo cáo |
| `ghidien` | Nhân viên ghi điện | Xem tuyến được giao và nhập chỉ số cuối kỳ |
| `nghiepvu` | Nhân viên nghiệp vụ | Xác nhận hoặc trả lại chỉ số, tra hóa đơn và gửi yêu cầu điều chỉnh |
| `thungan` | Thu ngân | Tra hóa đơn và ghi nhận thu tiền |

## Thử một luồng với dữ liệu Cầu Giấy

Database có **120 hộ giả lập trên 6 tuyến**, trải qua các kỳ **09, 10 và 11/2026**. Kỳ tháng 11 có sẵn hồ sơ để thử từng bước.

1. Đăng nhập bằng `ghidien`. Trong màn hình **Chỉ số**, lọc kỳ **11/2026** và trạng thái **Chưa ghi**. Chọn một hộ, nhập chỉ số cuối kỳ lớn hơn chỉ số đầu kỳ.
2. Đổi sang `nghiepvu`. Lọc **Chờ xác nhận**, chọn bản ghi vừa nhập và bấm **Xác nhận** để lập hóa đơn. Mở **Hóa đơn** để xem sản lượng và đơn giá từng bậc.
3. Đổi sang `thungan`. Tìm hóa đơn vừa lập và bấm **Thu tiền**. Chọn hình thức thanh toán; hệ thống thu toàn bộ số tiền hóa đơn trong một lần.
4. Đăng nhập lại bằng `quanly` và mở **Báo cáo** để xem tổng phải thu, đã thu và còn phải thu của kỳ.

Để thử quy trình điều chỉnh, dùng một hóa đơn tháng 11 chưa thu tiền hoặc mở các yêu cầu chờ duyệt có sẵn bằng tài khoản `quanly`.

## Dừng và chạy lại

Trong Docker Desktop, mở **Containers** rồi dừng nhóm `quanlydien-db`. Dữ liệu vẫn được lưu trong Docker volume. Khi cần chạy lại, khởi động nhóm này, chờ SQL Server sẵn sàng rồi mở ứng dụng.

Xem [ghi chú nâng cấp cơ sở dữ liệu](database/README.md) nếu máy đã cài một bản Phase 2 hoặc Phase 3 cũ.

## Tài khoản Admin

Vai trò Admin (mã SQL 5) có toàn bộ quyền nghiệp vụ: hồ sơ, biểu giá, kỳ ghi, phân công, ghi chỉ số mọi tuyến, xác nhận/trả lại, yêu cầu/duyệt điều chỉnh, thu tiền, in hóa đơn, báo cáo và tài khoản. Các điều kiện dữ liệu và trạng thái nghiệp vụ vẫn được kiểm tra.

Tài khoản mẫu: **`admin` / `123456`**. Database cũ cần cập nhật procedure bằng `phase3.sql` và thêm vai trò/tài khoản bằng `phase6-admin.sql`, hoặc chạy `docker compose run --rm schema`. Script không thay mật khẩu tài khoản admin đã tồn tại. Khởi động lại ứng dụng bằng bản build mới để đăng nhập vai trò mới.
