# PROJECT NOTES – MBA_QuyThaiHR

Tài liệu ghi chú kỹ thuật dành cho người tiếp nhận source code, giảng viên hướng dẫn và thành viên phát triển.

## 1. Mục đích tài liệu

Tài liệu này giải thích cách tổ chức source, ranh giới nghiệp vụ, luồng xử lý chính và các điểm cần kiểm tra khi chạy/bảo trì. Đây là ghi chú kỹ thuật, không thay thế báo cáo thực tập/đồ án hoặc tài liệu đặc tả chính thức.

## 2. Tổng quan kiến trúc

Dự án sử dụng ASP.NET Core MVC và mô hình phân lớp:

- **Domain:** định nghĩa entity và cấu trúc dữ liệu nghiệp vụ.
- **Application:** định nghĩa interface/command cho nghiệp vụ được tách lớp.
- **Infrastructure:** triển khai truy cập dữ liệu, DbContext, migration, seeder và service.
- **Web:** điểm vào HTTP, Controller, View, ViewModel, static assets và cấu hình ứng dụng.

Luồng điển hình:

```text
HTTP Request
  -> Routing / Middleware
  -> Controller (authentication/authorization + validation)
  -> Application service (nếu action sử dụng service)
  -> Infrastructure / ApplicationDbContext
  -> EF Core
  -> SQL Server
  -> View / JSON / File
```

Lưu ý: Không nên mô tả rằng toàn bộ Controller đều gọi Application Service. Một số action thao tác trực tiếp qua `ApplicationDbContext`; Payroll/Payment có service riêng.

## 3. Tài khoản, Identity và hồ sơ nhân viên

- ASP.NET Core Identity quản lý tài khoản, mật khẩu, cookie đăng nhập và Role.
- `MBA_Employees` lưu hồ sơ nhân viên phục vụ nghiệp vụ.
- Identity User và Employee là hai khái niệm khác nhau.
- Khi cần xác định nhân viên đang đăng nhập, hệ thống cần ánh xạ Identity User hiện tại sang hồ sơ Employee thông qua `UserId`.
- Không suy luận một nhân viên là tài khoản Accountant chỉ vì người đó xuất hiện trong dữ liệu lương. Accountant là Role của tài khoản vận hành module kế toán.

### Role nghiệp vụ

| Role | Phạm vi |
|---|---|
| `Admin` | Quản trị tài khoản, dashboard, audit/báo cáo |
| `HR` | Quản trị hồ sơ và nghiệp vụ nhân sự |
| `Accountant` | Bảng lương, thanh toán, báo cáo lương |
| `Employee` | Chức năng tự phục vụ của nhân viên |

Kiểm tra quyền phải được thực hiện ở server bằng `[Authorize]` hoặc logic kiểm tra quyền trong action/service. Việc ẩn menu ở giao diện không phải là biện pháp bảo mật đầy đủ.

## 4. Ranh giới nghiệp vụ theo Role

### 4.1 Admin
- Dashboard và dữ liệu tổng quan.
- Quản lý tài khoản Identity.
- Gán Role, chỉnh sửa/khóa tài khoản theo chức năng hiện có.
- Audit Log và báo cáo quản trị.

### 4.2 HR
- Phòng ban, chức vụ, nhân viên và hợp đồng.
- Ca làm việc và lịch phân ca.
- Chấm công, QR attendance.
- Nghỉ phép, yêu cầu điều chỉnh chấm công.
- Quy tắc và lịch sử vi phạm.

### 4.3 Accountant
- Tạo và cập nhật kỳ bảng lương.
- Lưu chi tiết lương.
- Gửi bảng lương để duyệt.
- Phê duyệt/chốt bảng lương.
- Tạo và cập nhật giao dịch thanh toán.
- Báo cáo và xuất dữ liệu lương/thanh toán.

**Không đưa chức năng Employee Portal** như gửi nghỉ phép, xem lịch cá nhân hay tự chấm công vào mô tả trách nhiệm của Accountant. Accountant xử lý bảng lương/thanh toán ở cấp nghiệp vụ kế toán.

### 4.4 Employee
- Xem thông tin cá nhân.
- Xem dữ liệu lịch/chấm công cá nhân theo quyền.
- Gửi/hủy yêu cầu nghỉ phép.
- Xem lương và lịch sử lương cá nhân.

## 5. Luồng nghiệp vụ Payroll và Payment

Luồng trạng thái cần được đối chiếu với enum/constant và service hiện tại trước khi thay đổi:

```text
Draft -> Pending -> Approved -> Paid
```

Ý nghĩa tổng quát:
1. **Draft:** kỳ lương đang được lập/chỉnh sửa.
2. **Pending:** đã gửi chờ phê duyệt.
3. **Approved:** đã được phê duyệt/chốt; kỳ lương có `FinalizedAt`.
4. **Paid:** toàn bộ chi tiết lương thuộc kỳ đã được thanh toán theo điều kiện của hệ thống.

Các quy tắc cần giữ:
- Không tạo payment cho kỳ lương chưa Approved hoặc chưa Finalized.
- Không tạo nhiều payment cho cùng một PayrollDetail nếu hệ thống quy định một chi tiết lương chỉ có một giao dịch.
- Không sửa giao dịch đã Paid nếu service đang khóa trạng thái này.
- Không tự ý cập nhật trạng thái Payroll thành Paid bằng SQL nếu chưa thỏa điều kiện thanh toán.
- Kiểm tra transaction và validation trong service trước khi chỉnh sửa logic.

Công thức tổng quát được dùng trong nghiệp vụ tính lương (đối chiếu tên property thực tế trong command/service):

```text
GrossSalary = BaseSalary + Allowance + Bonus + OvertimePay + OtherIncome
Deduction   = SocialInsurance + HealthInsurance
              + UnemploymentInsurance + PersonalIncomeTax
              + OtherDeduction
NetSalary   = GrossSalary - Deduction
```

Cần kiểm tra các khoản thu/khấu trừ không âm và NetSalary không âm theo validation/check constraint của database.

## 6. Dữ liệu và Entity theo nhóm

| Nhóm | Entity/DbSet tiêu biểu | Ý nghĩa |
|---|---|---|
| Tổ chức | Employees, Departments, Positions, Contracts | Hồ sơ và cơ cấu |
| Lịch làm | WorkShifts, Schedules, Holidays | Ca và lịch |
| Chấm công | QrAttendanceSessions, EmployeeQrTokens, AttendanceRecords | Phiên QR và bản ghi công |
| Điều chỉnh | AttendanceAdjustmentRequests | Yêu cầu điều chỉnh công |
| Nghỉ/vi phạm | LeaveRequests, AttendanceViolationRules, AttendanceViolationRecords | Nghỉ phép và quy tắc vi phạm |
| Lương | SalaryStructures, Payrolls, PayrollDetails, PayrollPayments | Cấu trúc lương, kỳ lương, chi tiết và thanh toán |
| Quản trị | AuditLogs | Nhật ký thao tác |

Tên DbSet/entity ở bảng trên là tên tham chiếu theo cấu trúc đã trao đổi; khi viết truy vấn hoặc sửa mapping, phải mở `ApplicationDbContext` và entity hiện tại để xác nhận chính xác.

## 7. Những điểm cần kiểm tra khi chạy

1. Đúng Startup Project (Web).
2. Đúng Target Framework và .NET SDK.
3. Connection string trỏ đúng SQL Server/database.
4. Database đã cập nhật migration tương ứng.
5. Seeder có được gọi trong môi trường hiện tại hay không.
6. Role và tài khoản demo đã được tạo.
7. `Employee.UserId` liên kết đúng Identity User nếu chức năng cần hồ sơ nhân viên hiện tại.
8. Các route/Action sử dụng đúng tiền tố `MBA_` / `mba_` theo source thực tế.
9. Kiểm tra quyền truy cập ở server, không chỉ kiểm tra menu.
10. Kiểm tra dữ liệu mẫu có nhất quán với trạng thái Payroll/Payment.

## 8. Quy tắc khi chỉnh sửa source

- Giữ nguyên tiền tố `MBA_` trong tên class/file/route nếu source hiện tại đang sử dụng.
- Không đổi tên Controller/Action tùy tiện vì có thể làm hỏng URL, `asp-controller`, `asp-action`, redirect hoặc JavaScript gọi API.
- Trước khi sửa entity: kiểm tra `ApplicationDbContext`, Fluent API, migration và các nơi sử dụng property.
- Trước khi tạo migration: đọc migration gần nhất và `ApplicationDbContextModelSnapshot`.
- Không chỉnh schema bằng cách đoán tên cột từ SQL export cũ.
- Không đưa nghiệp vụ của Employee sang Accountant hoặc ngược lại.
- Giữ nguyên dữ liệu seed hiện có nếu chỉ cần bổ sung dữ liệu; tránh xóa/ghi đè insert không liên quan.
- Khi thay đổi UI dùng chung (`_Layout`, sidebar, header), kiểm tra cả bốn Role.

## 9. Git – những gì nên commit

Nên commit:
- Source code `.cs`, `.cshtml`, `.css`, `.js`.
- Project/solution files `.sln`, `.csproj`.
- EF Core migrations.
- README, PROJECT_NOTES và tài liệu cần thiết.
- Static assets do dự án sử dụng.
- `.gitignore`.

Không commit:
- `bin/`, `obj/`.
- `.vs/`, cache IDE và file tạm.
- `TestResults/`, log build/runtime.
- `appsettings.*.json` chứa secret thật.
- File database có dữ liệu cá nhân hoặc dữ liệu nhạy cảm.
- Package/cache đã được NuGet restore tự sinh.

`bin` và `obj` được tạo lại bằng build/restore. Giảng viên clone repository có thể chạy `dotnet restore` và `dotnet build`; không cần nhận các thư mục này từ Git.

## 10. Checklist trước khi đẩy Git

- [ ] Build thành công trên máy local.
- [ ] Chạy thử project Web.
- [ ] Không còn mật khẩu/connection string nhạy cảm trong file được commit.
- [ ] Đã thêm `.gitignore`.
- [ ] Đã loại `bin/`, `obj/`, `.vs/`.
- [ ] Đã giữ migrations và các file cấu hình mẫu không chứa secret.
- [ ] README có hướng dẫn cấu hình database và chạy ứng dụng.
- [ ] Các tài khoản demo/mật khẩu (nếu công bố) chỉ là tài khoản giả lập, được phép chia sẻ.
- [ ] Các chức năng đang làm dở được ghi rõ, không mô tả như đã hoàn thiện.
- [ ] Kiểm tra `git status` và nội dung commit trước khi push.

## 11. Những thông tin cần xác nhận trước khi nộp

- Tên đề tài chính thức theo quyết định/đề cương.
- Tên solution và tên project thực tế.
- Phiên bản SDK/package đúng trong `.csproj`.
- Cách tạo database và tên migration mới nhất.
- Danh sách chức năng hoàn thành/chưa hoàn thành.
- Cách tạo tài khoản demo và việc có được phép công khai thông tin đăng nhập hay không.
