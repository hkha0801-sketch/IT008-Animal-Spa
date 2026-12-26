# Phạm vi Dashboard Admin và đối chiếu Receptionist

## Căn cứ

Ưu tiên [Use Case v3, mục 1.1](https://docs.google.com/document/d/1nJ4w58HywUQ4-RnsH6J1CvB3tP7Ez4kI/edit), [Quy tắc nghiệp vụ v3, BR-AUTH-03 và bảng phân quyền](https://docs.google.com/document/d/1j_Yg1vNG-3X4rDQaga1iPLR8nRL8br1H/edit), [ERD, operation.staff](https://docs.google.com/document/d/1pZbEsfauUgQbtkVWFLT371d7C51a70FT/edit) và [Diagram, trang 2 và CUS-06](https://drive.google.com/file/d/1JJp4m01eQ7oknw5RhQtXXFlqdqxu6Q1O/view) ngày 19/11/2026. [SRS v1](https://drive.google.com/file/d/1_mky5J-4Ey4TJm8jQSkRrx-ZNmW6nq9H/view) mô tả Admin ngoài role nhân viên. ERD mới hơn đã thêm ADMIN vào staff.role. Cần xác nhận phiên bản BE đang triển khai.

## Dashboard Admin tối thiểu đề xuất

1. Đăng nhập nội bộ bằng điện thoại và mật khẩu. CUS-06 dùng POST /api/auth/staff/login. Lấy role từ phản hồi đã xác thực. Không suy quyền từ chức danh hoặc nút đăng nhập.
2. Khi role là admin, mở AdminDashboard với tên, role và Logout. Không tải trước dữ liệu quầy. Đăng xuất sử dụng lại MainWindow.SignOut.
3. Theo Diagram, Admin có quyền quản lý hồ sơ khách. Liệt kê khách và mở hồ sơ qua CUSTOMER_LIST, CARD_CUSTOMER và CUSTOMER_DETAIL nếu API cho phép. Kiểm tra riêng quyền đọc thú cưng vì GetCustomerAsync hiện tải cả hồ sơ lẫn danh sách pet. Chỉ bật thêm, sửa, vô hiệu hóa khi đã xác nhận từng quyền. Khi API trả 403, báo thiếu quyền và giữ khả năng đăng xuất.
4. Không tự cấp quyền tra cứu rảnh/bận, giảm giá hoặc sửa vai trò. Tài liệu chưa đặc tả API quản trị tài khoản, đặt lại mật khẩu, nhật ký hay cấu hình hệ thống cho Admin. Đây là đề xuất cần chốt nếu muốn mở rộng.

## Khi mục tiêu là quản lý spa

Manager quản lý danh mục, dịch vụ, nhân viên, phòng, ca làm, giảm giá và theo dõi nghiệp vụ. Có thể tái sử dụng các luồng quầy và bổ sung màn quản lý theo RES-01, OPS-01 đến OPS-07 và BILL-02. Các quyền ghi cần đối chiếu policy BE. Không dùng tài khoản Admin để thay thế Manager.

## Đối chiếu mã hiện có

- Views/LoginViews.xaml.cs chỉ đưa ra Customer, Staff, Receptionist. Services/PetSpaApi.cs gọi POST /api/auth/login. MainWindow.xaml.cs chuyển manager vào ReceptionistDashboard và chưa nhận admin.
- Customers có tìm kiếm và hồ sơ. CUS-03 mô tả mật khẩu khi mở tài khoản khách nhưng SaveCustomerAsync chưa gửi trường này. Cần kiểm tra hợp đồng thực tế trước khi đổi form.
- Service List cho phép tra cứu. Booking dùng serviceOptionIds và lưu bản nháp. Booking List điều hướng theo trạng thái.
- Room & Staff tra cứu khả dụng. Session Group chỉ cho hủy phiên chờ chưa bắt đầu. Nhắc việc cần assignment ID đã biết.
- Billing giới hạn giảm giá cho manager. Các API BILL-01 đến BILL-04 được ghi là đề xuất trong Use Case. Trường paymentQrBase64 là quy ước mới của client, cần BE hỗ trợ.
- Các kiểm tra tĩnh và smoke test nội bộ không xác nhận quyền thực tế, giao diện Windows hay endpoint đang chạy.

## Bản demo cục bộ

Chọn RECEP, nhập tài khoản `admin` và mật khẩu `123456`. Tài khoản này mở riêng Views/Admin/AdminDashboard, không cấp JWT và không truy cập dữ liệu BE. Overview hiển thị số liệu và hoạt động trong phiên. Accounts cho phép tìm, khóa và mở tài khoản mẫu. Customers và Roles chỉ đọc. Logout xóa phiên demo và quay lại LoginViews. Luồng ADMIN thật qua API chưa triển khai.
