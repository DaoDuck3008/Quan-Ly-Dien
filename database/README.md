# QuanLyDien · Đăng nhập SQL Server

Trên máy đã cấu hình tại chỗ, mở QuanLyDien.slnx và nhấn F5.

| Tên đăng nhập | Vai trò |
|---|---|
| quanly | Quản lý chi nhánh |
| ghidien | Nhân viên ghi điện |
| nghiepvu | Nhân viên nghiệp vụ |
| thungan | Thu ngân |

Cả bốn tài khoản demo dùng mật khẩu **123456**. Script seed lưu PBKDF2-SHA256 với salt riêng từng tài khoản và giữ nguyên tài khoản đã có.

## Cài trên một máy Windows khác

Bật Docker Desktop và chạy trong thư mục database bằng PowerShell 7. Bước seed và cấu hình ứng dụng cần sqlcmd trên máy Windows.

```powershell
$env:MSSQL_SA_PASSWORD = Read-Host "Mật khẩu sa của SQL Server Docker" -MaskInput
docker compose up -d --wait sqlserver
docker compose run --rm schema
$env:SQLCMDPASSWORD = $env:MSSQL_SA_PASSWORD
try {
    sqlcmd -S tcp:127.0.0.1,14333 -U sa -C -b -f 65001 -i .\seed.sql
    if ($LASTEXITCODE -ne 0) { throw "Seed thất bại" }
    .\configure-app.ps1
    sqlcmd -S tcp:127.0.0.1,14333 -U sa -C -b -f 65001 -i .\phase2-permissions.sql
    if ($LASTEXITCODE -ne 0) { throw "Không cấp được quyền Phase 2" }
    sqlcmd -S tcp:127.0.0.1,14333 -U sa -C -b -f 65001 -i .\phase3.sql
    if ($LASTEXITCODE -ne 0) { throw "Không cài được Phase 3" }
} finally {
    Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:MSSQL_SA_PASSWORD -ErrorAction SilentlyContinue
}
```

Script cấu hình tạo SQL login với quyền đọc bảng NGUOI_DUNG và ghi chuỗi kết nối vào QuanLyDien/connection.local.txt. Tệp này chỉ dành cho máy đang chạy và được bỏ qua khi đóng gói. Có thể cấu hình qua biến môi trường QUANLYDIEN_CONNECTION_STRING. Nếu đã tạo quanlydien_app nhưng mất cấu hình cục bộ, cung cấp thông tin của login hiện có qua biến này.

Đăng nhập đọc tài khoản từ SQL Server. Hồ sơ điện, biểu giá, kỳ ghi điện và phân công tuyến dùng SQL Server cho các thao tác được cấp quyền trong ứng dụng. Khi nâng cấp từ Phase 1 trên máy đã cấu hình, chỉ cần chạy phase2-permissions.sql bằng sa để cấp quyền cho login ứng dụng.

Ghi chỉ số, hóa đơn, thu tiền, yêu cầu điều chỉnh và báo cáo cuối kỳ đọc dữ liệu từ SQL Server. Tài khoản ứng dụng thực hiện các cập nhật Phase 3 qua thủ tục SQL kiểm tra vai trò và trạng thái bản ghi.

## Cập nhật từ Phase 2

Với database Phase 2 đã chuẩn hóa nhóm giá, chạy lệnh bên dưới trong thư mục database bằng tài khoản quản trị SQL Server. Sau đó đóng ứng dụng đang chạy và mở lại bản mới.

```powershell
$env:SQLCMDPASSWORD = Read-Host "Mật khẩu sa" -MaskInput
try {
    sqlcmd -S tcp:127.0.0.1,14333 -U sa -C -b -f 65001 -i .\phase3.sql
    if ($LASTEXITCODE -ne 0) { throw "Không cài được Phase 3" }
} finally {
    Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue
}
```

Biểu giá của hóa đơn được chọn theo nhóm giá hợp đồng và ngày kết thúc kỳ ghi. Mỗi điểm sử dụng có tối đa một hóa đơn mỗi kỳ. Khi duyệt điều chỉnh, hệ thống tính lại theo biểu giá đã lưu trên hóa đơn. Hóa đơn đã phát sinh khoản thu hoặc công tơ đã có chỉ số kỳ sau cần xử lý ngoài luồng điều chỉnh của bài tập.

## Chuẩn hóa nhóm giá trên database hiện có

Với database đã tạo từ Phase 2, chạy lệnh sau bằng tài khoản quản trị SQL Server trước khi mở bản ứng dụng mới.

```powershell
$env:SQLCMDPASSWORD = Read-Host "Mật khẩu sa" -MaskInput
try {
    sqlcmd -S tcp:127.0.0.1,14333 -U sa -C -b -f 65001 -i .\tariff-group-migration.sql
    if ($LASTEXITCODE -ne 0) { throw "Cập nhật nhóm giá thất bại" }
} finally {
    Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue
}
```

Script đổi mã mẫu DEMO_SINH_HOAT thành SINH_HOAT và giữ nguyên ID hợp đồng, biểu giá cùng các hóa đơn đã liên kết. Nếu hai mã cũ và mới đang có phiên bản giá trùng hiệu lực, script dừng để người quản lý rà soát.


## Bộ dữ liệu vận hành Cầu Giấy

`seed.sql` nạp 120 hộ sinh hoạt giả lập trong ba kỳ 09, 10 và 11/2026, chia theo 6 tuyến ở khu vực Cầu Giấy cũ. Tên và chi tiết địa chỉ được tạo cho bài tập. Các số điện thoại được che một phần. Hai kỳ đầu có đủ chỉ số và hóa đơn. Kỳ tháng 11 có hồ sơ chưa ghi, chờ xác nhận, bị trả lại và đã lập hóa đơn, kèm các tình huống thu tiền và điều chỉnh.

Biểu giá tháng 11 lấy từ phụ lục [Quyết định 2892/QĐ-BCT](https://www.evn.com.vn/userfile/User/tcdl/files/2026/11/1_QD-BCT_2026_2892-20261104131123509.pdf#page=3). Biểu giá tháng 09 và 10 là giá mô phỏng. Cả ba kỳ dùng VAT 8% theo phạm vi giảm thuế tại [Nghị quyết 204/2025/QH15](https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/6/204-qh15.signed.pdf#page=1).

Trên database đã cài đặt, có thể chạy lại `seed.sql` bằng lệnh nạp seed ở trên. Lần nạp thành công đầu tiên thay bộ mẫu Hoa Mai và ghi dấu đã nạp. Những lần chạy tiếp theo giữ nguyên dữ liệu đang có.
