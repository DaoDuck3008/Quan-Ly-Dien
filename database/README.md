# Cập nhật cơ sở dữ liệu

Xem [README ở thư mục gốc](../README.md) để cài dự án lần đầu và chạy thử.

## Cập nhật từ bản cũ

Chạy lại `docker compose run --rm schema` từ thư mục gốc để cập nhật bảng, chuẩn hóa nhóm giá, nạp dữ liệu và cấp quyền. Các lần chạy tiếp theo giữ nguyên tài khoản SQL hiện có và bộ dữ liệu Cầu Giấy đã nạp.

Biểu giá của hóa đơn được chọn theo nhóm giá hợp đồng và ngày kết thúc kỳ ghi. Khi duyệt điều chỉnh, hệ thống tính lại theo biểu giá đã lưu trên hóa đơn.

## Tạo, sửa tài khoản hoặc đặt lại mật khẩu không lưu được

Nếu vẫn đọc được danh sách nhưng SQL báo lỗi 229 khi lưu, kiểm tra quyền của tài khoản SQL ứng dụng. `phase4-accounts.sql` cấp quyền INSERT và UPDATE các cột cần thiết trên bảng `NGUOI_DUNG`. Database cũ chưa chạy script này có thể đăng nhập và xem danh sách bình thường nhưng không tạo, sửa tài khoản hay đặt lại mật khẩu được.

Chạy `docker compose run --rm schema` để áp dụng đầy đủ các bản cập nhật, hoặc chạy riêng `phase4-accounts.sql` bằng sqlcmd. Script chỉ bổ sung quyền, không đổi mật khẩu hay dữ liệu tài khoản hiện có.

## Bộ dữ liệu vận hành Cầu Giấy

`seed.sql` nạp 120 hộ sinh hoạt giả lập trong ba kỳ 09, 10 và 11/2026, chia theo 6 tuyến ở khu vực Cầu Giấy cũ. Tên và chi tiết địa chỉ được tạo cho bài tập. Các số điện thoại được che một phần. Hai kỳ đầu có đủ chỉ số và hóa đơn. Kỳ tháng 11 có hồ sơ chưa ghi, chờ xác nhận, bị trả lại và đã lập hóa đơn, kèm các tình huống thu tiền và điều chỉnh.

Biểu giá tháng 11 lấy từ phụ lục [Quyết định 2892/QĐ-BCT](https://www.evn.com.vn/userfile/User/tcdl/files/2026/11/1_QD-BCT_2026_2892-20261104131123509.pdf#page=3). Biểu giá tháng 09 và 10 là giá mô phỏng. Cả ba kỳ dùng VAT 8% theo phạm vi giảm thuế tại [Nghị quyết 204/2025/QH15](https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/6/204-qh15.signed.pdf#page=1).

Trên database đã cài đặt, có thể nạp dữ liệu bằng lệnh `docker compose run --rm schema` từ thư mục gốc. Lần nạp thành công đầu tiên thay bộ mẫu Hoa Mai và ghi dấu đã nạp. Những lần chạy tiếp theo giữ nguyên dữ liệu đang có.

## Vai trò Admin

`phase6-admin.sql` mở rộng mã vai trò lên 1–5 và tạo tài khoản mẫu `admin` / `123456` nếu chưa có. Cần cập nhật cả `phase3.sql` để các procedure ghi chỉ số, xác nhận, điều chỉnh và thu tiền nhận vai trò 5. `init.sql` đã bao gồm cả hai script. Migration giữ nguyên tài khoản admin đã tồn tại; nếu tên admin đang thuộc vai trò khác, script dừng và không tự đổi tài khoản đó.

## Thanh toán toàn bộ hóa đơn

Ứng dụng chỉ cho chọn hình thức thanh toán, tự lấy toàn bộ dư nợ và thu một lần. `QLD_ThuTien` cũng kiểm tra số tiền bằng toàn bộ dư nợ, từ chối thu thiếu, thừa, thu trùng hoặc thu khi đang chờ điều chỉnh. Cập nhật database cũ bằng `phase3.sql` hoặc `docker compose run --rm schema`.

Dữ liệu mẫu mới chỉ có hóa đơn chưa thanh toán hoặc đã thanh toán đủ. Lịch sử giao dịch đã tồn tại được giữ nguyên; hóa đơn cũ có khoản thu trước đây phải thanh toán hết phần dư nợ còn lại trong lần thu tiếp theo. Báo cáo vẫn tổng hợp phải thu/đã thu/còn phải thu giữa các hóa đơn.
