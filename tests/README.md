# Test nghiệp vụ

Chạy từ thư mục gốc trên Windows, khi Docker SQL Server đang chạy:

```powershell
./tests/run-business-smoke.ps1
```

Script tạo database và login SQL tạm với tên `QuanLyDien_Smoke_<GUID>`, nạp schema và dữ liệu mẫu rồi chạy test. Database và login tạm được xóa trong `finally`; không sửa dữ liệu ứng dụng đang dùng. Có thể truyền `-Container` và `-Port` nếu cấu hình Docker khác mặc định.

Test gồm: đăng nhập bốn vai trò; hộp tạo hồ sơ hiển thị và bắt buộc chọn tuyến; lưu tuyến/chỉ số ban đầu; điều kiện ngày lắp và phân công theo kỳ; ghi, trả lại, xác nhận chỉ số; điều chỉnh và chuyển chỉ số sang kỳ sau; thu đủ tiền một lần, từ chối thu thiếu/thừa và thu trùng; hóa đơn không tiêu thụ; phân bổ đủ năm bậc và làm tròn VAT; báo cáo thu tiền.

Để áp dụng sửa nghiệp vụ lên database ứng dụng hiện tại, chạy lại `database/phase3.sql` bằng sqlcmd hoặc chạy `docker compose run --rm schema` theo hướng dẫn chính. Sau đó đóng và chạy lại ứng dụng bằng bản build mới.
