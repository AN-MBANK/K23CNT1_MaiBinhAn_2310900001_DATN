# K23CNT1_MaiBinhAn_2310900001_DATN

## 1. Giới thiệu đồ án

**Tên hệ thống:** MBA_QuyThaiHR – Hệ thống quản lý nhân sự  
**Loại ứng dụng:** Web Application  
**Mục tiêu:** Xây dựng hệ thống hỗ trợ quản lý thông tin nhân sự và các nghiệp vụ nhân sự trong doanh nghiệp, phân quyền theo từng nhóm người dùng.

Hệ thống được phát triển bằng ASP.NET Core MVC, Entity Framework Core, ASP.NET Core Identity và SQL Server.

> Ghi chú: Tên đề tài chính thức, phạm vi nghiệp vụ cuối cùng và thông tin sinh viên cần được rà soát theo đề cương/bìa báo cáo trước khi nộp.

## 2. Công nghệ sử dụng

- C# và .NET 10
- ASP.NET Core MVC
- Entity Framework Core
- ASP.NET Core Identity
- SQL Server
- Razor Views, HTML, CSS, JavaScript và Bootstrap (đối chiếu lại phiên bản/package trong project)
- Visual Studio / Visual Studio Code

## 3. Kiến trúc dự án

Solution được tổ chức theo hướng phân lớp:

| Project/layer | Trách nhiệm |
|---|---|
| `MBA_QuyThaiHR.Domain` | Entity và các mô hình nghiệp vụ cốt lõi |
| `MBA_QuyThaiHR.Application` | Interface, command và hợp đồng nghiệp vụ |
| `MBA_QuyThaiHR.Infrastructure` | DbContext, EF Core, migration, seed dữ liệu và triển khai service |
| `MBA_QuyThaiHR.Web` | MVC Controller, View, ViewModel, cấu hình và tài nguyên giao diện |

Luồng xử lý tổng quát:

```text
Browser
  -> ASP.NET Core MVC Controller
  -> Application service/interface (đối với nghiệp vụ được tách service)
  -> Infrastructure / Entity Framework Core
  -> SQL Server
  -> View / JSON / File response
```

Không phải mọi chức năng đều đi qua Application Service. Một số Controller truy vấn/lưu dữ liệu thông qua `ApplicationDbContext`; nghiệp vụ bảng lương và thanh toán có service riêng.

## 4. Các nhóm chức năng

### Admin
- Dashboard và thống kê tổng quan.
- Quản lý tài khoản.
- Phân quyền và trạng thái tài khoản.
- Theo dõi nhật ký hoạt động (Audit Log) và báo cáo theo chức năng đã triển khai.

### HR
- Quản lý phòng ban, chức vụ và nhân viên.
- Quản lý hợp đồng.
- Quản lý ca làm việc và lịch phân ca.
- Quản lý chấm công, chấm công QR.
- Xử lý đơn nghỉ phép và yêu cầu điều chỉnh chấm công.
- Theo dõi quy tắc/lịch sử vi phạm chấm công.

### Accountant
- Lập và quản lý bảng lương.
- Xem chi tiết bảng lương.
- Gửi bảng lương để duyệt và thực hiện bước phê duyệt.
- Quản lý giao dịch thanh toán.
- Xem và xuất báo cáo lương/thanh toán.

### Employee
- Xem thông tin cá nhân theo tài khoản đăng nhập.
- Xem lịch làm việc và thông tin chấm công theo chức năng đã triển khai.
- Gửi/hủy yêu cầu nghỉ phép.
- Xem bảng lương và lịch sử lương cá nhân.

## 5. Phân quyền và bảo mật

Hệ thống sử dụng ASP.NET Core Identity để quản lý tài khoản đăng nhập và Role.

Các Role nghiệp vụ:
- `Admin`
- `HR`
- `Accountant`
- `Employee`

Các khu vực chức năng được bảo vệ ở phía server bằng `[Authorize]`/kiểm tra Role. Giao diện ẩn/hiện menu chỉ hỗ trợ trải nghiệm người dùng, không thay thế kiểm tra quyền tại Controller/Action.

Identity User là tài khoản đăng nhập; hồ sơ nhân viên trong `MBA_Employees` là dữ liệu nghiệp vụ riêng và có thể liên kết với Identity thông qua `UserId`.

## 6. Cơ sở dữ liệu

- Hệ quản trị: Microsoft SQL Server.
- Truy cập dữ liệu: Entity Framework Core.
- Cấu hình entity/quan hệ: `ApplicationDbContext` và Fluent API.
- Thay đổi schema: EF Core Migrations.
- Dữ liệu khởi tạo: Seeder trong Infrastructure (nếu được bật trong cấu hình chạy).

Các nhóm dữ liệu chính gồm:
- Tổ chức: nhân viên, phòng ban, chức vụ, hợp đồng.
- Lịch làm: ca làm việc, lịch phân ca, ngày nghỉ.
- Chấm công: phiên QR, token QR, bản ghi chấm công, yêu cầu điều chỉnh.
- Nghỉ phép và vi phạm.
- Lương: cấu trúc lương, kỳ lương, chi tiết lương, thanh toán.
- Quản trị: tài khoản Identity và Audit Log.

## 7. Hướng dẫn chạy dự án

### Yêu cầu
- Cài .NET SDK tương thích với Target Framework của solution (hiện project được phát triển trên .NET 10).
- SQL Server hoặc SQL Server Express/LocalDB phù hợp với connection string.
- Visual Studio hoặc IDE hỗ trợ ASP.NET Core.

### Các bước
1. Clone repository.
2. Mở solution `.sln` bằng Visual Studio hoặc mở thư mục solution bằng terminal.
3. Cấu hình connection string trong `appsettings.json` hoặc User Secrets. Không commit mật khẩu database thật.
4. Khôi phục NuGet packages.
5. Kiểm tra project Web là Startup Project.
6. Áp dụng migration nếu database chưa được cập nhật:

```bash
dotnet restore
dotnet ef database update --project <Infrastructure-project> --startup-project <Web-project>
dotnet run --project <Web-project>
```

Thay `<Infrastructure-project>` và `<Web-project>` bằng đường dẫn project thực tế trong solution. Nếu solution dùng Package Manager Console, có thể dùng lệnh EF tương ứng sau khi chọn đúng Default Project và Startup Project.

## 8. Cấu hình và dữ liệu nhạy cảm

- Không đưa mật khẩu thật, connection string chứa thông tin xác thực, API key hoặc dữ liệu cá nhân thật lên Git.
- Ưu tiên User Secrets hoặc biến môi trường cho cấu hình riêng của máy.
- Chỉ sử dụng dữ liệu demo đã được làm giả/ẩn danh khi chia sẻ repository.
- Không commit file database có dữ liệu cá nhân nếu chưa được phép.

## 9. Cấu trúc tài liệu

- `README.md`: giới thiệu, công nghệ, kiến trúc, chức năng và cách chạy.
- `PROJECT_NOTES.md`: ghi chú kỹ thuật, luồng nghiệp vụ, quy ước và checklist bảo trì.
- `.gitignore`: loại trừ file sinh ra khi build, file cấu hình cục bộ và dữ liệu nhạy cảm.

## 10. Trạng thái và giới hạn

README này mô tả kiến trúc và nhóm nghiệp vụ theo thông tin dự án hiện có. Trước khi phát hành/nộp đồ án, cần kiểm tra lại:
- Tên đề tài chính thức và thông tin bìa.
- Tên project/đường dẫn chính xác trong solution.
- Phiên bản SDK/package thực tế.
- Connection string và cách seed database.
- Những chức năng đã hoàn thiện so với chức năng mới ở mức giao diện hoặc đang phát triển.
