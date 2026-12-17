
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Employee;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Department;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Attendance;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Shift;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Contract;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Approval;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using ClosedXML.Excel;
using System.Security.Cryptography;
using System.Text;
using QRCoder;
namespace MBA_QuyThaiHR.Web.MBA_Controllers;

[Authorize(Roles = "HR")]
public class MBA_HRController : Controller
{
    private readonly ApplicationDbContext _context;

    public MBA_HRController(ApplicationDbContext context)
    {
        _context = context;
    }

    // =========================
    // CÁC TRANG HR
    // =========================

    public IActionResult mba_Index() => View();

    [HttpGet]
    public async Task<IActionResult> DashboardData()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
        var nextMonth = firstDayOfMonth.AddMonths(1);

        // 1. Nhân sự
        var totalEmployees = await _context.Employees.CountAsync();

        var activeEmployees = await _context.Employees
            .CountAsync(e => e.IsActive);

        var inactiveEmployees = totalEmployees - activeEmployees;

        var newEmployees = await _context.Employees
            .CountAsync(e => e.HireDate >= firstDayOfMonth &&
                             e.HireDate < nextMonth);

        // 2. Loại hợp đồng
        var contractTypes = await _context.Contracts
            .AsNoTracking()
            .Where(c => c.IsActive)
            .GroupBy(c => c.ContractType)
            .Select(g => new
            {
                type = g.Key,
                count = g.Count()
            })
            .ToListAsync();

        var officialContracts = contractTypes
            .Where(x =>
                x.type.Contains("chính thức",
                    StringComparison.OrdinalIgnoreCase) ||
                x.type.Contains("official",
                    StringComparison.OrdinalIgnoreCase) ||
                x.type.Contains("permanent",
                    StringComparison.OrdinalIgnoreCase))
            .Sum(x => x.count);

        var probationContracts = contractTypes
            .Where(x =>
                x.type.Contains("thử việc",
                    StringComparison.OrdinalIgnoreCase) ||
                x.type.Contains("probation",
                    StringComparison.OrdinalIgnoreCase))
            .Sum(x => x.count);

        // 3. Chờ duyệt
        var pendingLeaves = await _context.LeaveRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == "Pending");

        var pendingAttendance = await _context.AttendanceAdjustmentRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == "Pending");

        var pendingApprovals = pendingLeaves + pendingAttendance;

        // 4. Chấm công hôm nay
        var todayAttendance = await _context.AttendanceRecords
            .AsNoTracking()
            .Where(x => x.CheckInTime >= today &&
                        x.CheckInTime < tomorrow)
            .Select(x => x.EmployeeId)
            .Distinct()
            .CountAsync();

        // 5. Công việc nhân sự
        var contractTypeStats = await _context.Contracts
            .AsNoTracking()
            .Where(c => c.IsActive)
            .GroupBy(c => c.ContractType)
            .Select(g => new
            {
                contractType = g.Key,
                count = g.Count()
            })
            .OrderByDescending(x => x.count)
            .ToListAsync();

        var activeContracts = contractTypeStats.Sum(x => x.count);

        // 6. Hoạt động gần đây
        var activities = await _context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(6)
            .Select(x => new
            {
                action = x.Action,
                entity = x.EntityName,
                details = x.Details,
                createdAt = x.CreatedAt
            })
            .ToListAsync();

        // 7. Các yêu cầu đang chờ xử lý
        var pendingLeaveItems = await _context.LeaveRequests
            .AsNoTracking()
            .Where(x => x.Status == "Pending")
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new
            {
                type = "Nghỉ phép",
                employee = x.Employee.FullName,
                date = x.CreatedAt,
                content = (string?)x.Reason
            })
            .ToListAsync();

        var pendingAttendanceItems = await _context.AttendanceAdjustmentRequests
            .AsNoTracking()
            .Where(x => x.Status == "Pending")
            .OrderByDescending(x => x.CreatedAt)
            .Take(5)
            .Select(x => new
            {
                type = "Điều chỉnh chấm công",
                employee = x.Employee.FullName,
                date = x.CreatedAt,
                content = (string?)x.Reason
            })
            .ToListAsync();

        var pendingItems = pendingLeaveItems
            .Select(x => new
            {
                x.type,
                x.employee,
                x.date,
                x.content
            })
            .Concat(pendingAttendanceItems.Select(x => new
            {
                x.type,
                x.employee,
                x.date,
                x.content
            }))
            .OrderByDescending(x => x.date)
            .Take(6)
            .ToList();

        return Json(new
        {

            success = true,

            statistics = new
            {
                totalEmployees,
                activeEmployees,
                inactiveEmployees,
                newEmployees,
                pendingApprovals,
                pendingLeaves,
                pendingAttendance,
                todayAttendance,
                activeContracts
            },
            contractTypes = contractTypeStats,
            activities,
            pendingItems
        });
    }


    public IActionResult mba_Employees() => View();

    public IActionResult mba_Attendance() => View();

    public IActionResult mba_AttendanceViolationRules() => View();

    public IActionResult mba_AttendanceViolationHistory() => View();
    public IActionResult mba_Approvals() => View();

    public IActionResult mba_Organization() => View();
    // =========================
    // API: DANH SÁCH PHÒNG BAN
    // GET /HR/DepartmentsData
    // =========================

    [HttpGet]
    public async Task<IActionResult> DepartmentsData()
    {
        var departments = await _context.Departments
            .AsNoTracking()
            .Include(d => d.Manager)
            .OrderBy(d => d.DepartmentCode)
            .Select(d => new
            {
                id = d.DepartmentId,
                code = d.DepartmentCode,
                name = d.DepartmentName,
                description = d.Description,

                managerEmployeeId = d.ManagerEmployeeId,
                manager = d.Manager != null
                    ? d.Manager.FullName
                    : "Chưa bổ nhiệm",

                employeeCount = d.Employees.Count(),

                status = d.IsActive ? "active" : "inactive"
            })
            .ToListAsync();

        var total = await _context.Departments.CountAsync();

        var active = await _context.Departments
            .CountAsync(d => d.IsActive);

        var inactive = total - active;

        var totalEmployees = await _context.Employees.CountAsync();

        return Json(new
        {
            success = true,
            data = departments,
            statistics = new
            {
                total,
                active,
                inactive,
                totalEmployees
            }
        });
    }
    // =========================
    // API: DANH SÁCH CHỨC VỤ
    // GET /HR/PositionsData
    // =========================

    [HttpGet]
    public async Task<IActionResult> PositionsData()
    {
        var positions = await _context.Positions
            .AsNoTracking()
            .OrderBy(p => p.PositionId)
            .Select(p => new
            {
                id = p.PositionId,
                code = p.PositionCode,
                name = p.PositionName,
                description = p.Description,
                employeeCount = p.Employees.Count(),
                status = p.IsActive ? "active" : "inactive"
            })
            .ToListAsync();

        var total = await _context.Positions.CountAsync();

        var active = await _context.Positions
            .CountAsync(p => p.IsActive);

        var inactive = total - active;

        var totalEmployees = await _context.Employees.CountAsync();

        return Json(new
        {
            success = true,
            data = positions,
            statistics = new
            {
                total,
                active,
                inactive,
                totalEmployees
            }
        });
    }// =========================
     // API: THÊM CHỨC VỤ
     // POST /HR/CreatePosition
     // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePosition(
        [FromBody] MBAPosition model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ."
            });
        }

        var positionCode = model.PositionCode?.Trim();
        var positionName = model.PositionName?.Trim();

        if (string.IsNullOrWhiteSpace(positionCode) ||
            string.IsNullOrWhiteSpace(positionName))
        {
            return BadRequest(new
            {
                success = false,
                message = "Mã chức vụ và tên chức vụ không được để trống."
            });
        }

        var codeExists = await _context.Positions
            .AnyAsync(p => p.PositionCode == positionCode);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã chức vụ đã tồn tại."
            });
        }

        var position = new MBAPosition
        {
            PositionCode = positionCode,
            PositionName = positionName,
            Description = model.Description?.Trim(),
            IsActive = model.IsActive
        };

        await using var transaction =
         await _context.Database.BeginTransactionAsync();

        _context.Positions.Add(position);

        await _context.SaveChangesAsync();

        AddHrAuditLog(
            "Thêm chức vụ",
            "Position",
            position.PositionId.ToString(),
            $"Đã tạo chức vụ {position.PositionName} ({position.PositionCode}).");

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new
        {
            success = true,
            message = "Thêm chức vụ thành công.",
            positionId = position.PositionId
        });

    }
    // =========================
    // API: CẬP NHẬT CHỨC VỤ
    // POST /HR/UpdatePosition
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePosition(
        [FromBody] MBAPosition model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ."
            });
        }

        var position = await _context.Positions
            .FirstOrDefaultAsync(p => p.PositionId == model.PositionId);

        if (position == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy chức vụ."
            });
        }

        var positionCode = model.PositionCode?.Trim();
        var positionName = model.PositionName?.Trim();

        if (string.IsNullOrWhiteSpace(positionCode) ||
            string.IsNullOrWhiteSpace(positionName))
        {
            return BadRequest(new
            {
                success = false,
                message = "Mã chức vụ và tên chức vụ không được để trống."
            });
        }

        var codeExists = await _context.Positions
            .AnyAsync(p =>
                p.PositionCode == positionCode &&
                p.PositionId != model.PositionId);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã chức vụ đã được sử dụng."
            });
        }

        position.PositionCode = positionCode;
        position.PositionName = positionName;
        position.Description = model.Description?.Trim();
        position.IsActive = model.IsActive;

        AddHrAuditLog(
                "Cập nhật chức vụ",
                "Position",
                position.PositionId.ToString(),
                $"Đã cập nhật chức vụ {position.PositionName} ({position.PositionCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Cập nhật chức vụ thành công."
        });
    }

    // =========================
    // API: XÓA CHỨC VỤ
    // POST /HR/DeletePosition/{id}
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePosition(int id)
    {
        var position = await _context.Positions
            .FirstOrDefaultAsync(p => p.PositionId == id);

        if (position == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy chức vụ."
            });
        }

        var hasEmployees = await _context.Employees
            .AnyAsync(e => e.PositionId == id);

        if (hasEmployees)
        {
            return Conflict(new
            {
                success = false,
                message = "Chức vụ đang có nhân viên. Không thể xóa."
            });
        }

        AddHrAuditLog(
                "Xóa chức vụ",
                "Position",
                position.PositionId.ToString(),
                $"Đã xóa chức vụ {position.PositionName} ({position.PositionCode}).");

        _context.Positions.Remove(position);

        await _context.SaveChangesAsync();
        return Ok(new
        {
            success = true,
            message = "Xóa chức vụ thành công."
        });
    }
    // =========================
    // API: THÊM PHÒNG BAN
    // POST /HR/CreateDepartment
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(
        [FromBody] MBA_CreateDepartmentRequest model)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ.",
                errors
            });
        }

        var departmentCode = model.DepartmentCode.Trim();
        var departmentName = model.DepartmentName.Trim();

        // Kiểm tra mã phòng ban trùng
        var codeExists = await _context.Departments
            .AnyAsync(d => d.DepartmentCode == departmentCode);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã phòng ban đã tồn tại."
            });
        }

        // Kiểm tra trưởng phòng nếu được chọn
        if (model.ManagerEmployeeId.HasValue)
        {
            var manager = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == model.ManagerEmployeeId.Value
                    && e.IsActive);

            if (manager == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Trưởng phòng không hợp lệ hoặc đã ngừng hoạt động."
                });
            }

            var alreadyManager = await _context.Departments
                .AnyAsync(d =>
                    d.ManagerEmployeeId == model.ManagerEmployeeId.Value);

            if (alreadyManager)
            {
                return Conflict(new
                {
                    success = false,
                    message = "Nhân viên này đã là trưởng phòng của đơn vị khác."
                });
            }
        }

        var department = new MBADepartment
        {
            DepartmentCode = departmentCode,
            DepartmentName = departmentName,
            Description = model.Description?.Trim(),
            ManagerEmployeeId = model.ManagerEmployeeId,
            IsActive = model.IsActive
        };

        await using var transaction =
        await _context.Database.BeginTransactionAsync();

        _context.Departments.Add(department);

        await _context.SaveChangesAsync();

        AddHrAuditLog(
            "Thêm phòng ban",
            "Department",
            department.DepartmentId.ToString(),
            $"Đã tạo phòng ban {department.DepartmentName} ({department.DepartmentCode}).");

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new
        {
            success = true,
            message = "Thêm phòng ban thành công.",
            departmentId = department.DepartmentId
        });
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDepartment(
    [FromBody] MBA_UpdateDepartmentRequest model)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ.",
                errors
            });
        }

        var department = await _context.Departments
            .FirstOrDefaultAsync(d => d.DepartmentId == model.DepartmentId);

        if (department == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy phòng ban."
            });
        }

        var departmentCode = model.DepartmentCode.Trim();
        var departmentName = model.DepartmentName.Trim();

        // Kiểm tra mã phòng ban trùng
        var codeExists = await _context.Departments.AnyAsync(d =>
            d.DepartmentId != model.DepartmentId &&
            d.DepartmentCode == departmentCode);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã phòng ban đã tồn tại."
            });
        }

        // Kiểm tra trưởng phòng
        if (model.ManagerEmployeeId.HasValue)
        {
            var manager = await _context.Employees
                .FirstOrDefaultAsync(e =>
                    e.EmployeeId == model.ManagerEmployeeId.Value &&
                    e.IsActive &&
                    e.DepartmentId == model.DepartmentId);

            if (manager == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Trưởng phòng phải là nhân viên đang hoạt động thuộc phòng ban này."
                });
            }

            var alreadyManager = await _context.Departments.AnyAsync(d =>
                d.DepartmentId != model.DepartmentId &&
                d.ManagerEmployeeId == model.ManagerEmployeeId.Value);

            if (alreadyManager)
            {
                return Conflict(new
                {
                    success = false,
                    message = "Nhân viên này đã là trưởng phòng của phòng ban khác."
                });
            }
        }

        // Cập nhật thông tin
        department.DepartmentCode = departmentCode;
        department.DepartmentName = departmentName;
        department.Description = model.Description?.Trim();
        department.ManagerEmployeeId = model.ManagerEmployeeId;
        department.IsActive = model.IsActive;

        AddHrAuditLog(
                "Cập nhật phòng ban",
                "Department",
                department.DepartmentId.ToString(),
                $"Đã cập nhật phòng ban {department.DepartmentName} ({department.DepartmentCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Cập nhật phòng ban thành công."
        });
    }
    [HttpGet]
    public async Task<IActionResult> DepartmentManagers(int departmentId)
    {
        var departmentExists = await _context.Departments
            .AnyAsync(d => d.DepartmentId == departmentId);

        if (!departmentExists)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy phòng ban."
            });
        }

        var managers = await _context.Employees
            .AsNoTracking()
            .Where(e =>
                e.DepartmentId == departmentId &&
                e.IsActive &&
                !_context.Departments.Any(d =>
                    d.ManagerEmployeeId == e.EmployeeId &&
                    d.DepartmentId != departmentId))
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                id = e.EmployeeId,
                code = e.EmployeeCode,
                name = e.FullName
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = managers
        });
    }


    public IActionResult Contracts() => View();

    // =============================================
    // API: DANH SÁCH HỢP ĐỒNG
    // GET /HR/ContractsData
    // =============================================
    [HttpGet]
    public async Task<IActionResult> ContractsData()
    {
        var today = DateTime.Today;
        var soonDate = today.AddDays(30);

        var contracts = await _context.Contracts
            .AsNoTracking()
            .Include(c => c.Employee)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                id = c.ContractId,
                code = c.ContractNumber,
                employeeId = c.EmployeeId,
                employee = c.Employee.FullName,
                employeeCode = c.Employee.EmployeeCode,
                type = c.ContractType,
                start = c.StartDate.ToString("yyyy-MM-dd"),
                end = c.EndDate.HasValue
                    ? c.EndDate.Value.ToString("yyyy-MM-dd")
                    : null,
                salary = c.BaseSalary,
                notes = c.Notes,
                isActive = c.IsActive,
                status = !c.IsActive
                    ? "inactive"
                    : c.EndDate.HasValue && c.EndDate.Value.Date < today
                        ? "expired"
                        : c.EndDate.HasValue && c.EndDate.Value.Date <= soonDate
                            ? "soon"
                            : "active"
            })
            .ToListAsync();

        var employees = await _context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                id = e.EmployeeId,
                code = e.EmployeeCode,
                name = e.FullName
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = contracts,
            employees
        });
    }

    // =============================================
    // API: THÊM HỢP ĐỒNG
    // POST /HR/CreateContract
    // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateContract(
        [FromBody] MBA_ContractRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu hợp đồng không hợp lệ."
            });
        }

        var contractNumber = model.ContractNumber.Trim();

        var codeExists = await _context.Contracts
            .AnyAsync(c => c.ContractNumber == contractNumber);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã hợp đồng đã tồn tại."
            });
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == model.EmployeeId && e.IsActive);

        if (employee == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Nhân viên không tồn tại hoặc đã ngừng hoạt động."
            });
        }

        if (model.EndDate.HasValue &&
            model.EndDate.Value.Date < model.StartDate.Date)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."
            });
        }

        if (model.BaseSalary < 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Mức lương không được âm."
            });
        }

        var contract = new MBAContract
        {
            ContractNumber = contractNumber,
            EmployeeId = model.EmployeeId,
            ContractType = model.ContractType.Trim(),
            StartDate = model.StartDate.Date,
            EndDate = model.EndDate?.Date,
            BaseSalary = model.BaseSalary,
            Notes = model.Notes?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Contracts.Add(contract);
        await _context.SaveChangesAsync();

        AddHrAuditLog(
            "Thêm hợp đồng",
            "Contract",
            contract.ContractId.ToString(),
            $"Đã tạo hợp đồng {contract.ContractNumber} cho nhân viên {employee.FullName} ({employee.EmployeeCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Thêm hợp đồng thành công.",
            id = contract.ContractId
        });
    }

    // =============================================
    // API: CẬP NHẬT HỢP ĐỒNG
    // POST /HR/UpdateContract/{id}
    // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateContract(
        int id,
        [FromBody] MBA_ContractRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu hợp đồng không hợp lệ."
            });
        }

        var contract = await _context.Contracts
            .FirstOrDefaultAsync(c => c.ContractId == id);

        if (contract == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hợp đồng."
            });
        }

        var contractNumber = model.ContractNumber.Trim();

        var codeExists = await _context.Contracts
            .AnyAsync(c =>
                c.ContractNumber == contractNumber &&
                c.ContractId != id);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã hợp đồng đã được sử dụng."
            });
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == model.EmployeeId && e.IsActive);

        if (employee == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Nhân viên không tồn tại hoặc đã ngừng hoạt động."
            });
        }

        if (model.EndDate.HasValue &&
            model.EndDate.Value.Date < model.StartDate.Date)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu."
            });
        }

        if (model.BaseSalary < 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Mức lương không được âm."
            });
        }

        contract.ContractNumber = contractNumber;
        contract.EmployeeId = model.EmployeeId;
        contract.ContractType = model.ContractType.Trim();
        contract.StartDate = model.StartDate.Date;
        contract.EndDate = model.EndDate?.Date;
        contract.BaseSalary = model.BaseSalary;
        contract.Notes = model.Notes?.Trim();

        AddHrAuditLog(
            "Cập nhật hợp đồng",
            "Contract",
            contract.ContractId.ToString(),
            $"Đã cập nhật hợp đồng {contract.ContractNumber} của nhân viên {employee.FullName} ({employee.EmployeeCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Cập nhật hợp đồng thành công."
        });
    }

    // =============================================
    // API: NGỪNG / KHÔI PHỤC HỢP ĐỒNG
    // POST /HR/ToggleContractStatus/{id}
    // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleContractStatus(int id)
    {
        var contract = await _context.Contracts
            .Include(c => c.Employee)
            .FirstOrDefaultAsync(c => c.ContractId == id);

        if (contract == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hợp đồng."
            });
        }

        contract.IsActive = !contract.IsActive;

        AddHrAuditLog(
            contract.IsActive ? "Khôi phục hợp đồng" : "Ngừng hợp đồng",
            "Contract",
            contract.ContractId.ToString(),
            $"Đã {(contract.IsActive ? "khôi phục" : "ngừng")} hợp đồng {contract.ContractNumber} của nhân viên {contract.Employee.FullName}.");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            isActive = contract.IsActive,
            message = contract.IsActive
                ? "Đã khôi phục hợp đồng."
                : "Đã ngừng hợp đồng."
        });
    }


    public IActionResult Schedules() => View("Schedules");   
    // =============================================
    // API: LỊCH LÀM VIỆC
    // GET /HR/SchedulesData
    // =============================================
    [HttpGet]
    public async Task<IActionResult> SchedulesData(
        string? dateFrom,
        string? dateTo,
        int? employeeId)
    {
        DateOnly? from = null;
        DateOnly? to = null;

        if (!string.IsNullOrWhiteSpace(dateFrom))
        {
            if (!DateOnly.TryParseExact(
                dateFrom,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var parsed))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Ngày bắt đầu không hợp lệ."
                });
            }

            from = parsed;
        }

        if (!string.IsNullOrWhiteSpace(dateTo))
        {
            if (!DateOnly.TryParseExact(
                dateTo,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var parsed))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Ngày kết thúc không hợp lệ."
                });
            }

            to = parsed;
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày bắt đầu không được sau ngày kết thúc."
            });
        }

        var query = _context.Schedules
            .AsNoTracking()
            .Include(s => s.Employee)
            .Include(s => s.Shift)
            .Where(s => s.IsActive);

        if (from.HasValue)
            query = query.Where(s => s.WorkDate >= from.Value);

        if (to.HasValue)
            query = query.Where(s => s.WorkDate <= to.Value);

        if (employeeId.HasValue && employeeId.Value > 0)
            query = query.Where(s => s.EmployeeId == employeeId.Value);

        var schedules = await query
            .OrderBy(s => s.WorkDate)
            .ThenBy(s => s.Shift.StartTime)
            .ThenBy(s => s.Employee.EmployeeCode)
            .Select(s => new
            {
                id = s.ScheduleId,
                employeeId = s.EmployeeId,
                employeeCode = s.Employee.EmployeeCode,
                employeeName = s.Employee.FullName,
                shiftId = s.ShiftId,
                shiftCode = s.Shift.ShiftCode,
                shiftName = s.Shift.ShiftName,
                startTime = s.Shift.StartTime.ToString(@"hh\:mm"),
                endTime = s.Shift.EndTime.ToString(@"hh\:mm"),
                isOvernight = s.Shift.IsOvernight,
                workDate = s.WorkDate.ToString("yyyy-MM-dd"),
                notes = s.Notes,
                isActive = s.IsActive
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = schedules,
            statistics = new
            {
                total = schedules.Count,
                employees = schedules
                    .Select(s => s.employeeId)
                    .Distinct()
                    .Count()
            }
        });
    }// =============================================
     // API: LOOKUP NHÂN VIÊN VÀ CA LÀM
     // GET /HR/ScheduleLookups
     // =============================================
    [HttpGet]
    public async Task<IActionResult> ScheduleLookups()
    {
        var employees = await _context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                id = e.EmployeeId,
                code = e.EmployeeCode,
                name = e.FullName
            })
            .ToListAsync();

        var shifts = await _context.WorkShifts
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.StartTime)
            .Select(s => new
            {
                id = s.ShiftId,
                code = s.ShiftCode,
                name = s.ShiftName,
                start = s.StartTime.ToString(@"hh\:mm"),
                end = s.EndTime.ToString(@"hh\:mm"),
                isOvernight = s.IsOvernight
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            employees,
            shifts
        });
    }// =============================================
     // API: TẠO LỊCH PHÂN CA
     // POST /HR/CreateSchedule
     // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(
        int employeeId,
        int shiftId,
        string workDate,
        string? notes)
    {
        if (!DateOnly.TryParseExact(
            workDate,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out var date))
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày làm việc không hợp lệ."
            });
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == employeeId &&
                e.IsActive);

        if (employee == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Nhân viên không tồn tại hoặc đã nghỉ việc."
            });
        }

        var shift = await _context.WorkShifts
            .FirstOrDefaultAsync(s =>
                s.ShiftId == shiftId &&
                s.IsActive);

        if (shift == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ca làm việc không tồn tại hoặc đã ngừng hoạt động."
            });
        }

        var duplicate = await _context.Schedules.AnyAsync(s =>
            s.EmployeeId == employeeId &&
            s.ShiftId == shiftId &&
            s.WorkDate == date &&
            s.IsActive);

        if (duplicate)
        {
            return BadRequest(new
            {
                success = false,
                message = "Nhân viên đã được phân ca này trong ngày."
            });
        }

        // Kiểm tra lịch trùng giờ, bao gồm ca qua đêm.
        var existingSchedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Shift)
            .Where(s =>
                s.EmployeeId == employeeId &&
                s.IsActive &&
                s.WorkDate >= date.AddDays(-1) &&
                s.WorkDate <= date.AddDays(1))
            .ToListAsync();

        var newStart = date.ToDateTime(
            TimeOnly.FromTimeSpan(shift.StartTime));

        var newEnd = date.ToDateTime(
            TimeOnly.FromTimeSpan(shift.EndTime));

        if (shift.IsOvernight || shift.EndTime <= shift.StartTime)
            newEnd = newEnd.AddDays(1);

        var hasOverlap = existingSchedules.Any(s =>
        {
            var oldStart = s.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(s.Shift.StartTime));

            var oldEnd = s.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(s.Shift.EndTime));

            if (s.Shift.IsOvernight ||
                s.Shift.EndTime <= s.Shift.StartTime)
            {
                oldEnd = oldEnd.AddDays(1);
            }

            return newStart < oldEnd && newEnd > oldStart;
        });

        if (hasOverlap)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ca làm việc bị trùng thời gian với lịch đã phân công."
            });
        }

        var schedule = new MBASchedule
        {
            EmployeeId = employeeId,
            ShiftId = shiftId,
            WorkDate = date,
            Notes = string.IsNullOrWhiteSpace(notes)
                ? null
                : notes.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Schedules.Add(schedule);

        await _context.SaveChangesAsync();

        AddHrAuditLog(
            "Phân ca làm việc",
            "Schedule",
            schedule.ScheduleId.ToString(),
            $"Đã phân ca {shift.ShiftName} ngày {date:dd/MM/yyyy} cho nhân viên {employee.EmployeeCode}.");

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Phân ca làm việc thành công."
        });
    }// =============================================
     // API: CẬP NHẬT LỊCH PHÂN CA
     // POST /HR/UpdateSchedule
     // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSchedule(
        int scheduleId,
        int employeeId,
        int shiftId,
        string workDate,
        string? notes)
    {
        var schedule = await _context.Schedules
            .FirstOrDefaultAsync(s =>
                s.ScheduleId == scheduleId &&
                s.IsActive);

        if (schedule == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy lịch phân công."
            });
        }

        if (!DateOnly.TryParseExact(
            workDate,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out var date))
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày làm việc không hợp lệ."
            });
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == employeeId &&
                e.IsActive);

        var shift = await _context.WorkShifts
            .FirstOrDefaultAsync(s =>
                s.ShiftId == shiftId &&
                s.IsActive);

        if (employee == null || shift == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Nhân viên hoặc ca làm việc không hợp lệ."
            });
        }

        var duplicate = await _context.Schedules.AnyAsync(s =>
            s.ScheduleId != scheduleId &&
            s.EmployeeId == employeeId &&
            s.ShiftId == shiftId &&
            s.WorkDate == date &&
            s.IsActive);

        if (duplicate)
        {
            return BadRequest(new
            {
                success = false,
                message = "Lịch phân công này đã tồn tại."
            });
        }

        var existingSchedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Shift)
            .Where(s =>
                s.ScheduleId != scheduleId &&
                s.EmployeeId == employeeId &&
                s.IsActive &&
                s.WorkDate >= date.AddDays(-1) &&
                s.WorkDate <= date.AddDays(1))
            .ToListAsync();

        var newStart = date.ToDateTime(
            TimeOnly.FromTimeSpan(shift.StartTime));

        var newEnd = date.ToDateTime(
            TimeOnly.FromTimeSpan(shift.EndTime));

        if (shift.IsOvernight || shift.EndTime <= shift.StartTime)
            newEnd = newEnd.AddDays(1);

        var hasOverlap = existingSchedules.Any(s =>
        {
            var oldStart = s.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(s.Shift.StartTime));

            var oldEnd = s.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(s.Shift.EndTime));

            if (s.Shift.IsOvernight ||
                s.Shift.EndTime <= s.Shift.StartTime)
            {
                oldEnd = oldEnd.AddDays(1);
            }

            return newStart < oldEnd && newEnd > oldStart;
        });

        if (hasOverlap)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ca làm việc bị trùng thời gian với lịch đã phân công."
            });
        }

        schedule.EmployeeId = employeeId;
        schedule.ShiftId = shiftId;
        schedule.WorkDate = date;
        schedule.Notes = string.IsNullOrWhiteSpace(notes)
            ? null
            : notes.Trim();

        AddHrAuditLog(
            "Cập nhật lịch phân ca",
            "Schedule",
            schedule.ScheduleId.ToString(),
            $"Đã cập nhật lịch làm việc của nhân viên {employee.EmployeeCode} ngày {date:dd/MM/yyyy}.");

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Cập nhật lịch làm việc thành công."
        });
    }// =============================================
     // API: HỦY LỊCH PHÂN CA
     // POST /HR/DeleteSchedule
     // =============================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(int scheduleId)
    {
        var schedule = await _context.Schedules
            .Include(s => s.Employee)
            .Include(s => s.Shift)
            .FirstOrDefaultAsync(s =>
                s.ScheduleId == scheduleId &&
                s.IsActive);

        if (schedule == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy lịch phân công."
            });
        }

        schedule.IsActive = false;

        AddHrAuditLog(
            "Hủy lịch phân ca",
            "Schedule",
            schedule.ScheduleId.ToString(),
            $"Đã hủy ca {schedule.Shift.ShiftName} ngày {schedule.WorkDate:dd/MM/yyyy} của nhân viên {schedule.Employee.EmployeeCode}.");

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Đã hủy lịch phân công."
        });
    }
    public IActionResult Shifts() => View();

    // =============================================
    // API: DANH SÁCH CA LÀM VIỆC
    // GET /HR/ShiftsData
    // =============================================

    [HttpGet]
    public async Task<IActionResult> ShiftsData(
        string? keyword,
        string? status)
    {
        var query = _context.WorkShifts
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(s =>
                s.ShiftCode.Contains(keyword) ||
                s.ShiftName.Contains(keyword));
        }

        if (string.Equals(status, "active",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => s.IsActive);
        }
        else if (string.Equals(status, "inactive",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(s => !s.IsActive);
        }

        var shiftEntities = await query
    .OrderBy(s => s.StartTime)
    .ToListAsync();

        var shifts = shiftEntities
            .Select(s => new
            {
                id = s.ShiftId,
                code = s.ShiftCode,
                name = s.ShiftName,
                start = s.StartTime.ToString(@"hh\:mm"),
                end = s.EndTime.ToString(@"hh\:mm"),
                breakMinutes = s.BreakMinutes,
                lateGraceMinutes = s.LateGraceMinutes,
                earlyLeaveGraceMinutes = s.EarlyLeaveGraceMinutes,
                isOvernight = s.IsOvernight,
                status = s.IsActive ? "active" : "inactive"
            })
            .ToList();

        var allShifts = await _context.WorkShifts
            .AsNoTracking()
            .ToListAsync();

        var activeShifts = allShifts
            .Where(s => s.IsActive)
            .ToList();

        var totalMinutes = activeShifts.Sum(s =>
        {
            var minutes = (int)(s.EndTime - s.StartTime).TotalMinutes;

            if (s.IsOvernight)
                minutes += 24 * 60;

            return Math.Max(0, minutes - s.BreakMinutes);
        });

        var hours = totalMinutes / 60;
        var remainingMinutes = totalMinutes % 60;

        return Json(new
        {
            success = true,
            data = shifts,
            statistics = new
            {
                total = allShifts.Count,
                active = activeShifts.Count,
                totalMinutes,
                totalHoursText = remainingMinutes > 0
                    ? $"{hours} giờ {remainingMinutes} phút"
                    : $"{hours} giờ"
            }
        });
    }


    // =============================================
    // API: THÊM CA LÀM VIỆC
    // POST /HR/CreateShift
    // =============================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateShift(
    [FromForm] MBA_ShiftRequest model)
    {
        var validation = ValidateShift(model);

        if (validation != null)
            return BadRequest(new { success = false, message = validation });

        var code = model.ShiftCode.Trim().ToUpperInvariant();

        var exists = await _context.WorkShifts
            .AnyAsync(s => s.ShiftCode == code);

        if (exists)
            return BadRequest(new
            {
                success = false,
                message = "Mã ca làm việc đã tồn tại."
            });

        var shift = new MBAWorkShift
        {
            ShiftCode = code,
            ShiftName = model.ShiftName.Trim(),
            StartTime = TimeSpan.Parse(model.StartTime),
            EndTime = TimeSpan.Parse(model.EndTime),
            BreakMinutes = model.BreakMinutes,
            LateGraceMinutes = model.LateGraceMinutes,
            EarlyLeaveGraceMinutes = model.EarlyLeaveGraceMinutes,
            IsOvernight = false,
            IsActive = model.IsActive
        };

        await using var transaction =
         await _context.Database.BeginTransactionAsync();

        _context.WorkShifts.Add(shift);

        await _context.SaveChangesAsync();

        AddHrAuditLog(
            "Thêm ca làm việc",
            "WorkShift",
            shift.ShiftId.ToString(),
            $"Đã tạo ca làm việc {shift.ShiftName} ({shift.ShiftCode}).");

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Json(new
        {
            success = true,
            message = "Thêm ca làm việc thành công."
        });
    }


    // =============================================
    // API: CẬP NHẬT CA LÀM VIỆC
    // POST /HR/UpdateShift
    // =============================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateShift(
    [FromForm] MBA_ShiftRequest model)
    {
        if (model.ShiftId <= 0)
            return BadRequest(new
            {
                success = false,
                message = "Mã ca làm việc không hợp lệ."
            });

        var validation = ValidateShift(model);

        if (validation != null)
            return BadRequest(new { success = false, message = validation });

        var shift = await _context.WorkShifts
            .FirstOrDefaultAsync(s => s.ShiftId == model.ShiftId);

        if (shift == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy ca làm việc."
            });

        var code = model.ShiftCode.Trim().ToUpperInvariant();

        var duplicate = await _context.WorkShifts
            .AnyAsync(s =>
                s.ShiftCode == code &&
                s.ShiftId != model.ShiftId);

        if (duplicate)
            return BadRequest(new
            {
                success = false,
                message = "Mã ca làm việc đã được sử dụng."
            });

        shift.ShiftCode = code;
        shift.ShiftName = model.ShiftName.Trim();
        shift.StartTime = TimeSpan.Parse(model.StartTime);
        shift.EndTime = TimeSpan.Parse(model.EndTime);
        shift.BreakMinutes = model.BreakMinutes;
        shift.LateGraceMinutes = model.LateGraceMinutes;
        shift.EarlyLeaveGraceMinutes = model.EarlyLeaveGraceMinutes;
        shift.IsOvernight = false;
        shift.IsActive = model.IsActive;

        AddHrAuditLog(
                "Cập nhật ca làm việc",
                "WorkShift",
                shift.ShiftId.ToString(),
                $"Đã cập nhật ca làm việc {shift.ShiftName} ({shift.ShiftCode}).");

        return Json(new
        {
            success = true,
            message = "Cập nhật ca làm việc thành công."
        });
    }


    // =============================================
    // API: NGỪNG / KÍCH HOẠT CA LÀM VIỆC
    // POST /HR/DeleteShift
    // =============================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteShift(int shiftId)
    {
        var shift = await _context.WorkShifts
            .FirstOrDefaultAsync(s => s.ShiftId == shiftId);

        if (shift == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy ca làm việc."
            });

        // Không xóa vật lý vì lịch phân ca có thể đang tham chiếu.
        shift.IsActive = false;

        AddHrAuditLog(
            "Ngừng ca làm việc",
            "WorkShift",
            shift.ShiftId.ToString(),
            $"Đã ngừng hoạt động ca {shift.ShiftName} ({shift.ShiftCode}).");

        await _context.SaveChangesAsync();

        return Json(new
        {
            success = true,
            message = "Đã chuyển ca sang trạng thái ngừng hoạt động."
        });
    }




    private string? ValidateShift(MBA_ShiftRequest model)
    {
        if (string.IsNullOrWhiteSpace(model.ShiftCode))
            return "Vui lòng nhập mã ca.";

        if (model.ShiftCode.Trim().Length > 20)
            return "Mã ca không được vượt quá 20 ký tự.";

        if (string.IsNullOrWhiteSpace(model.ShiftName))
            return "Vui lòng nhập tên ca.";

        if (model.ShiftName.Trim().Length > 100)
            return "Tên ca không được vượt quá 100 ký tự.";

        if (!TimeSpan.TryParseExact(
            model.StartTime, @"hh\:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            out var start))
            return "Giờ bắt đầu không hợp lệ.";

        if (!TimeSpan.TryParseExact(
            model.EndTime, @"hh\:mm",
            System.Globalization.CultureInfo.InvariantCulture,
            out var end))
            return "Giờ kết thúc không hợp lệ.";

        if (start == end)
            return "Giờ bắt đầu và kết thúc không được trùng nhau.";

        if (model.BreakMinutes < 0 || model.BreakMinutes > 720)
            return "Thời gian nghỉ phải từ 0 đến 720 phút.";

        if (model.LateGraceMinutes < 0 || model.LateGraceMinutes > 720)
            return "Thời gian ân hạn đi muộn không hợp lệ.";

        if (model.EarlyLeaveGraceMinutes < 0 ||
            model.EarlyLeaveGraceMinutes > 720)
            return "Thời gian ân hạn về sớm không hợp lệ.";
        var grossMinutes = (int)(end - start).TotalMinutes;

        if (end <= start)
            return "Giờ kết thúc phải sau giờ bắt đầu.";

        if (model.BreakMinutes >= grossMinutes)
            return "Thời gian nghỉ phải nhỏ hơn tổng thời gian ca.";

        return null;
    }


    // =============================================
    // MODEL NHẬN DỮ LIỆU CA LÀM VIỆC
    // =============================================

    public sealed class ShiftInputModel
    {
        public int ShiftId { get; set; }

        public string ShiftCode { get; set; } = string.Empty;

        public string ShiftName { get; set; } = string.Empty;

        public string StartTime { get; set; } = string.Empty;

        public string EndTime { get; set; } = string.Empty;

        public int BreakMinutes { get; set; }

        public int LateGraceMinutes { get; set; }

        public int EarlyLeaveGraceMinutes { get; set; }

        public bool IsOvernight { get; set; }

        public bool IsActive { get; set; } = true;
    }


    public IActionResult AttendanceHistory() => View();
    // =============================================
    // API: LỊCH SỬ CHẤM CÔNG
    // GET /HR/AttendanceHistoryData
    // =============================================

    [HttpGet]
    public async Task<IActionResult> AttendanceHistoryData(
        string? month,
        int? employeeId,
        int? departmentId,
        string? status,
        int page = 1)
    {
        var result = await GetAttendanceHistoryRowsAsync(
            month, employeeId, departmentId, status);

        page = Math.Max(1, page);

        const int pageSize = 10;

        var totalRecords = result.Rows.Count;
        var totalPages = (int)Math.Ceiling(
            totalRecords / (double)pageSize);

        var data = result.Rows
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                workDate = x.WorkDate.ToString("dd/MM/yyyy"),
                employeeName = x.EmployeeName,
                employeeCode = x.EmployeeCode,
                departmentName = x.DepartmentName,
                shiftName = x.ShiftName,
                checkIn = x.CheckInTime?.ToString("HH:mm") ?? "--",
                checkOut = x.CheckOutTime?.ToString("HH:mm") ?? "--",
                totalHours = x.TotalHours.HasValue
                    ? x.TotalHours.Value.ToString("0.##")
                    : "--",
                status = x.Status,
                statusText = x.StatusText
            })
            .ToList();

        var employees = await _context.Employees
            .AsNoTracking()
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                id = e.EmployeeId,
                code = e.EmployeeCode,
                name = e.FullName
            })
            .ToListAsync();

        var departments = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.DepartmentName)
            .Select(d => new
            {
                id = d.DepartmentId,
                name = d.DepartmentName
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data,

            statistics = new
            {
                total = result.Rows.Count,
                ontime = result.Rows.Count(x => x.Status == "ontime"),
                late = result.Rows.Count(x => x.Status == "late"),
                absent = result.Rows.Count(x => x.Status == "absent")
            },

            filters = new
            {
                employees,
                departments
            },

            pagination = new
            {
                page,
                pageSize,
                totalRecords,
                totalPages
            }
        });
    }


    // =============================================
    // API: XUẤT EXCEL LỊCH SỬ CHẤM CÔNG
    // GET /HR/ExportAttendanceHistory
    // =============================================

    [HttpGet]
    public async Task<IActionResult> ExportAttendanceHistory(
        string? month,
        int? employeeId,
        int? departmentId,
        string? status)
    {
        var result = await GetAttendanceHistoryRowsAsync(
            month, employeeId, departmentId, status);

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Lịch sử chấm công");

        var headers = new[]
        {
        "Ngày làm việc",
        "Nhân viên",
        "Mã nhân viên",
        "Phòng ban",
        "Ca làm việc",
        "Giờ vào",
        "Giờ ra",
        "Tổng giờ",
        "Trạng thái"
    };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var header = worksheet.Range(1, 1, 1, headers.Length);

        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor =
            XLColor.FromHtml("#DCE6F1");

        int row = 2;

        foreach (var item in result.Rows)
        {
            worksheet.Cell(row, 1).Value =
                item.WorkDate.ToString("dd/MM/yyyy");

            worksheet.Cell(row, 2).Value = item.EmployeeName;
            worksheet.Cell(row, 3).Value = item.EmployeeCode;
            worksheet.Cell(row, 4).Value = item.DepartmentName;
            worksheet.Cell(row, 5).Value = item.ShiftName;

            worksheet.Cell(row, 6).Value =
                item.CheckInTime?.ToString("HH:mm") ?? "--";

            worksheet.Cell(row, 7).Value =
                item.CheckOutTime?.ToString("HH:mm") ?? "--";

            worksheet.Cell(row, 8).Value =
                item.TotalHours?.ToString("0.##") ?? "--";

            worksheet.Cell(row, 9).Value = item.StatusText;

            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        var fileName =
            $"LichSuChamCong_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }


    // =============================================
    // HÀM DÙNG CHUNG: LẤY DỮ LIỆU LỊCH SỬ CHẤM CÔNG
    // =============================================

    private async Task<AttendanceHistoryResult>
        GetAttendanceHistoryRowsAsync(
            string? month,
            int? employeeId,
            int? departmentId,
            string? status)
    {
        // Mặc định lấy tháng hiện tại
        DateTime selectedMonth;

        if (!DateTime.TryParseExact(
            month,
            "yyyy-MM",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out selectedMonth))
        {
            selectedMonth = DateTime.Today;
        }

        var startDate = new DateOnly(
            selectedMonth.Year,
            selectedMonth.Month,
            1);

        var endDate = startDate.AddMonths(1);

        var now = DateTime.Now;

        // 1. Lấy lịch làm việc trong tháng
        var schedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Employee)
                .ThenInclude(e => e.Department)
            .Include(s => s.Shift)
            .Where(s =>
                s.IsActive &&
                s.Shift.IsActive &&
                s.WorkDate >= startDate &&
                s.WorkDate < endDate)
            .ToListAsync();

        if (employeeId.HasValue)
        {
            schedules = schedules
                .Where(s => s.EmployeeId == employeeId.Value)
                .ToList();
        }

        if (departmentId.HasValue)
        {
            schedules = schedules
                .Where(s =>
                    s.Employee.DepartmentId == departmentId.Value)
                .ToList();
        }

        // 2. Tạo danh sách mã phiên theo ngày và ca
        var sessionCodes = schedules
            .Select(s =>
                $"ATT-{s.WorkDate:yyyyMMdd}-{s.ShiftId}")
            .Distinct()
            .ToList();

        // 3. Lấy phiên chấm công tương ứng
        var sessions = await _context.QrAttendanceSessions
            .AsNoTracking()
            .Where(s => sessionCodes.Contains(s.SessionCode))
            .ToDictionaryAsync(s => s.SessionCode);

        // 4. Lấy bản ghi chấm công
        var sessionIds = sessions.Values
            .Select(s => s.QrAttendanceSessionId)
            .ToList();

        var attendanceRecords = await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a => sessionIds.Contains(a.QrAttendanceSessionId))
            .ToListAsync();

        var attendanceLookup = attendanceRecords
            .ToDictionary(
                a => $"{a.EmployeeId}_{a.QrAttendanceSessionId}");

        // 5. Lấy ngày nghỉ lễ đang hoạt động
        var holidays = await _context.Holidays
            .AsNoTracking()
            .Where(h =>
                h.IsActive &&
                h.HolidayDate >= startDate &&
                h.HolidayDate < endDate)
            .Select(h => h.HolidayDate)
            .ToListAsync();

        var holidaySet = holidays.ToHashSet();

        // 6. Lấy đơn nghỉ phép đã được duyệt
        // ApprovedAt có giá trị là căn cứ xác định đã duyệt
        var approvedLeaves = await _context.LeaveRequests
            .AsNoTracking()
            .Where(l =>
                l.ApprovedAt != null &&
                l.StartDate < endDate &&
                l.EndDate >= startDate)
            .Select(l => new
            {
                l.EmployeeId,
                l.StartDate,
                l.EndDate
            })
            .ToListAsync();

        // 7. Tạo dữ liệu lịch sử: mỗi lịch làm việc là một lượt
        var rows = new List<AttendanceHistoryRow>();

        foreach (var schedule in schedules)
        {
            var sessionCode =
                $"ATT-{schedule.WorkDate:yyyyMMdd}-{schedule.ShiftId}";

            sessions.TryGetValue(sessionCode, out var session);

            MBAAttendanceRecord? record = null;

            if (session != null)
            {
                attendanceLookup.TryGetValue(
                    $"{schedule.EmployeeId}_{session.QrAttendanceSessionId}",
                    out record);
            }

            var shiftStart = schedule.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(schedule.Shift.StartTime));

            var shiftEnd = schedule.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(schedule.Shift.EndTime));

            if (schedule.Shift.IsOvernight)
            {
                shiftEnd = shiftEnd.AddDays(1);
            }

            string rowStatus;
            string statusText;

            if (record != null)
            {
                if (record.LateMinutes > 0)
                {
                    rowStatus = "late";
                    statusText = "Đi muộn";
                }
                else
                {
                    rowStatus = "ontime";
                    statusText = "Đúng giờ";
                }

                if (record.CheckOutTime == null)
                {
                    statusText = "Chưa checkout";
                }
            }
            else
            {
                bool isApprovedLeave = approvedLeaves.Any(l =>
                    l.EmployeeId == schedule.EmployeeId &&
                    l.StartDate <= schedule.WorkDate &&
                    l.EndDate >= schedule.WorkDate);

                bool isHoliday = holidaySet.Contains(schedule.WorkDate);

                if (isApprovedLeave)
                {
                    rowStatus = "leave";
                    statusText = "Nghỉ phép";
                }
                else if (isHoliday)
                {
                    rowStatus = "holiday";
                    statusText = "Ngày nghỉ lễ";
                }
                else if (now >= shiftEnd)
                {
                    rowStatus = "absent";
                    statusText = "Vắng mặt";
                }
                else
                {
                    rowStatus = "pending";
                    statusText = "Chưa chấm công";
                }
            }

            double? totalHours = null;

            if (record?.CheckOutTime != null)
            {
                var minutes = (
                    record.CheckOutTime.Value -
                    record.CheckInTime
                ).TotalMinutes - schedule.Shift.BreakMinutes;

                totalHours = Math.Max(0, minutes) / 60.0;
            }

            rows.Add(new AttendanceHistoryRow
            {
                WorkDate = schedule.WorkDate,
                EmployeeId = schedule.EmployeeId,

                EmployeeName = schedule.Employee.FullName,
                EmployeeCode = schedule.Employee.EmployeeCode,

                DepartmentName =
                    schedule.Employee.Department?.DepartmentName
                    ?? "Chưa phân công",

                ShiftName = schedule.Shift.ShiftName,

                CheckInTime = record?.CheckInTime,
                CheckOutTime = record?.CheckOutTime,

                TotalHours = totalHours,

                Status = rowStatus,
                StatusText = statusText
            });
        }

        // 8. Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            rows = rows
                .Where(x => string.Equals(
                    x.Status,
                    status,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 9. Sắp xếp theo ngày, sau đó theo giờ bắt đầu ca
        // Danh sách được giữ theo từng lịch làm việc/ca
        rows = rows
            .OrderByDescending(x => x.WorkDate)
            .ThenBy(x => x.EmployeeCode)
            .ToList();

        return new AttendanceHistoryResult
        {
            Rows = rows
        };
    }


    // =============================================
    // MODEL NỘI BỘ CHO LỊCH SỬ CHẤM CÔNG
    // =============================================

    private sealed class AttendanceHistoryRow
    {
        public DateOnly WorkDate { get; set; }

        public int EmployeeId { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        public string EmployeeCode { get; set; } = string.Empty;

        public string DepartmentName { get; set; } = string.Empty;

        public string ShiftName { get; set; } = string.Empty;

        public DateTime? CheckInTime { get; set; }

        public DateTime? CheckOutTime { get; set; }

        public double? TotalHours { get; set; }

        public string Status { get; set; } = string.Empty;

        public string StatusText { get; set; } = string.Empty;
    }

    private sealed class AttendanceHistoryResult
    {
        public List<AttendanceHistoryRow> Rows { get; set; } = new();
    }

    public IActionResult LeaveManagement() => View();
    // =====================================================
    // API: QUẢN LÝ NGHỈ PHÉP
    // GET /HR/LeaveManagementData
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> LeaveManagementData(
        string? keyword,
        string? leaveType,
        string? status,
        string? month,
        int page = 1)
    {
        // Kiểm tra định dạng tháng
        if (!string.IsNullOrWhiteSpace(month) &&
            !DateTime.TryParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
        {
            return BadRequest(new
            {
                success = false,
                message = "Tháng lọc không hợp lệ."
            });
        }

        // Truy vấn dữ liệu đơn nghỉ phép
        var query = _context.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .AsQueryable();

        // Tìm theo tên hoặc mã nhân viên
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(x =>
                x.Employee.FullName.Contains(keyword) ||
                x.Employee.EmployeeCode.Contains(keyword));
        }

        // Lọc theo loại nghỉ phép
        if (!string.IsNullOrWhiteSpace(leaveType))
        {
            query = query.Where(x =>
                x.LeaveType == leaveType);
        }

        // Lọc theo trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x =>
                x.Status == status);
        }

        // Lọc các đơn có thời gian nghỉ giao với tháng được chọn
        if (!string.IsNullOrWhiteSpace(month))
        {
            var monthDate = DateTime.ParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture);

            var monthStart = new DateOnly(
                monthDate.Year,
                monthDate.Month,
                1);

            var monthEnd = monthStart.AddMonths(1);

            query = query.Where(x =>
                x.StartDate < monthEnd &&
                x.EndDate >= monthStart);
        }

        // Lấy tổng số đơn sau khi lọc
        var totalRecords = await query.CountAsync();

        // Phân trang
        page = Math.Max(1, page);

        const int pageSize = 10;

        var totalPages = (int)Math.Ceiling(
            totalRecords / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Chuyển dữ liệu trả về View
        var data = requests.Select(x => new
        {
            id = x.LeaveRequestId,
            employeeId = x.EmployeeId,
            employeeName = x.Employee.FullName,
            employeeCode = x.Employee.EmployeeCode,
            leaveType = x.LeaveType,
            startDate = x.StartDate.ToString("dd/MM/yyyy"),
            endDate = x.EndDate.ToString("dd/MM/yyyy"),
            totalDays = x.EndDate.DayNumber -
                        x.StartDate.DayNumber + 1,
            reason = x.Reason,
            status = NormalizeApprovalStatus(x.Status),
            statusText = NormalizeApprovalStatus(x.Status) switch
            {
                "pending" => "Chờ phê duyệt",
                "approved" => "Đã phê duyệt",
                "rejected" => "Đã từ chối",
                _ => x.Status
            },
            createdAt = x.CreatedAt.ToString("dd/MM/yyyy HH:mm")
        }).ToList();

        // Thống kê toàn bộ đơn nghỉ phép
        var allRequests = await _context.LeaveRequests
            .AsNoTracking()
            .Select(x => x.Status)
            .ToListAsync();

        return Json(new
        {
            success = true,
            data,

            statistics = new
            {
                total = allRequests.Count,

                pending = allRequests.Count(x =>
                    NormalizeApprovalStatus(x) == "pending"),

                approved = allRequests.Count(x =>
                    NormalizeApprovalStatus(x) == "approved"),

                rejected = allRequests.Count(x =>
                    NormalizeApprovalStatus(x) == "rejected")
            },

            filters = new
            {
                leaveTypes = await _context.LeaveRequests
                    .AsNoTracking()
                    .Select(x => x.LeaveType)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync()
            },

            pagination = new
            {
                page,
                pageSize,
                totalRecords,
                totalPages
            }
        });
    }
    // =====================================================
    // API: XUẤT EXCEL QUẢN LÝ NGHỈ PHÉP
    // GET /HR/ExportLeaveManagement
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> ExportLeaveManagement(
        string? keyword,
        string? leaveType,
        string? status,
        string? month)
    {
        // Kiểm tra định dạng tháng
        if (!string.IsNullOrWhiteSpace(month) &&
            !DateTime.TryParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
        {
            return BadRequest("Tháng lọc không hợp lệ.");
        }

        var query = _context.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .AsQueryable();

        // Tìm kiếm nhân viên
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(x =>
                x.Employee.FullName.Contains(keyword) ||
                x.Employee.EmployeeCode.Contains(keyword));
        }

        // Lọc loại nghỉ
        if (!string.IsNullOrWhiteSpace(leaveType))
        {
            query = query.Where(x =>
                x.LeaveType == leaveType);
        }

        // Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x =>
                x.Status == status);
        }

        // Lọc tháng có thời gian nghỉ giao với tháng được chọn
        if (!string.IsNullOrWhiteSpace(month))
        {
            var monthDate = DateTime.ParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture);

            var monthStart = new DateOnly(
                monthDate.Year,
                monthDate.Month,
                1);

            var monthEnd = monthStart.AddMonths(1);

            query = query.Where(x =>
                x.StartDate < monthEnd &&
                x.EndDate >= monthStart);
        }

        var requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Quản lý nghỉ phép");

        var headers = new[]
        {
        "Mã đơn",
        "Mã nhân viên",
        "Tên nhân viên",
        "Loại nghỉ phép",
        "Từ ngày",
        "Đến ngày",
        "Số ngày",
        "Lý do",
        "Trạng thái",
        "Ngày tạo đơn"
    };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var headerRange = worksheet.Range(
            1, 1, 1, headers.Length);

        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor =
            XLColor.LightBlue;

        int row = 2;

        foreach (var item in requests)
        {
            var normalizedStatus =
                NormalizeApprovalStatus(item.Status);

            var statusText = normalizedStatus switch
            {
                "pending" => "Chờ phê duyệt",
                "approved" => "Đã phê duyệt",
                "rejected" => "Đã từ chối",
                _ => item.Status
            };

            worksheet.Cell(row, 1).Value = item.LeaveRequestId;
            worksheet.Cell(row, 2).Value = item.Employee.EmployeeCode;
            worksheet.Cell(row, 3).Value = item.Employee.FullName;
            worksheet.Cell(row, 4).Value = item.LeaveType;
            worksheet.Cell(row, 5).Value =
                item.StartDate.ToString("dd/MM/yyyy");
            worksheet.Cell(row, 6).Value =
                item.EndDate.ToString("dd/MM/yyyy");

            worksheet.Cell(row, 7).Value =
                item.EndDate.DayNumber -
                item.StartDate.DayNumber + 1;

            worksheet.Cell(row, 8).Value = item.Reason ?? "";
            worksheet.Cell(row, 9).Value = statusText;
            worksheet.Cell(row, 10).Value =
                item.CreatedAt.ToString("dd/MM/yyyy HH:mm");

            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        var fileName =
            $"QuanLyNghiPhep_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }// =====================================================
     // API: CẬP NHẬT ĐƠN NGHỈ PHÉP
     // POST /HR/UpdateLeaveRequest
     // =====================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLeaveRequest(
        int leaveRequestId,
        string leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string? reason)
    {
        if (leaveRequestId <= 0)
            return BadRequest(new
            {
                success = false,
                message = "Mã đơn nghỉ phép không hợp lệ."
            });

        if (string.IsNullOrWhiteSpace(leaveType))
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng chọn loại nghỉ phép."
            });

        if (startDate > endDate)
            return BadRequest(new
            {
                success = false,
                message = "Ngày bắt đầu không được sau ngày kết thúc."
            });

        var request = await _context.LeaveRequests
            .FirstOrDefaultAsync(x =>
                x.LeaveRequestId == leaveRequestId);

        if (request == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy đơn nghỉ phép."
            });

      

        request.LeaveType = leaveType.Trim();
        request.StartDate = startDate;
        request.EndDate = endDate;
        request.Reason = reason?.Trim();

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Cập nhật đơn nghỉ phép thành công."
        });
    }


    // =====================================================
    // API: XÓA ĐƠN NGHỈ PHÉP
    // POST /HR/DeleteLeaveRequest
    // =====================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLeaveRequest(
        int leaveRequestId)
    {
        if (leaveRequestId <= 0)
            return BadRequest(new
            {
                success = false,
                message = "Mã đơn nghỉ phép không hợp lệ."
            });

        var request = await _context.LeaveRequests
            .FirstOrDefaultAsync(x =>
                x.LeaveRequestId == leaveRequestId);

        if (request == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy đơn nghỉ phép."
            });

       
        _context.LeaveRequests.Remove(request);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Xóa đơn nghỉ phép thành công."
        });
    }
    public IActionResult ApprovalHistory() => View();
    
    // =========================================================
    // API: LỊCH SỬ PHÊ DUYỆT
    // GET /HR/ApprovalHistoryData
    // =========================================================

    [HttpGet]
    public async Task<IActionResult> ApprovalHistoryData(
        string? keyword,
        string? type,
        string? status,
        string? month)
    {
        if (!string.IsNullOrWhiteSpace(month) &&
            !DateTime.TryParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
        {
            return BadRequest(new
            {
                success = false,
                message = "Tháng xử lý không hợp lệ."
            });
        }

        var rows = await GetApprovalHistoryRowsAsync(
            keyword, type, status, month);

        return Json(new
        {
            success = true,
            data = rows.Select(x => new
            {
                id = x.Id,
                type = x.Type,
                employeeName = x.EmployeeName,
                employeeCode = x.EmployeeCode,
                requestType = x.RequestType,
                submittedAt = x.SubmittedAt.ToString("dd/MM/yyyy HH:mm"),
                processedBy = x.ProcessedBy,
                processedAt = x.ProcessedAt.ToString("dd/MM/yyyy HH:mm"),
                status = x.Status,
                detail = x.Detail,
                approvalNote = x.ApprovalNote
            }),

            statistics = new
            {
                total = rows.Count,
                approved = rows.Count(x => x.Status == "approved"),
                rejected = rows.Count(x => x.Status == "rejected")
            }
        });
    }


    // =========================================================
    // API: XUẤT EXCEL LỊCH SỬ PHÊ DUYỆT
    // GET /HR/ExportApprovalHistory
    // =========================================================

    [HttpGet]
    public async Task<IActionResult> ExportApprovalHistory(
        string? keyword,
        string? type,
        string? status,
        string? month)
    {
        if (!string.IsNullOrWhiteSpace(month) &&
            !DateTime.TryParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
        {
            return BadRequest("Tháng xử lý không hợp lệ.");
        }

        var rows = await GetApprovalHistoryRowsAsync(
            keyword, type, status, month);

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Lịch sử phê duyệt");

        var headers = new[]
        {
            "Mã yêu cầu",
            "Loại yêu cầu",
            "Nhân viên",
            "Mã nhân viên",
            "Chi tiết yêu cầu",
            "Ngày gửi",
            "Người xử lý",
            "Ngày xử lý",
            "Kết quả",
            "Ghi chú xử lý"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var header = worksheet.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor =
            XLColor.FromHtml("#DCE6F1");

        int row = 2;

        foreach (var item in rows)
        {
            worksheet.Cell(row, 1).Value = item.Id;
            worksheet.Cell(row, 2).Value = item.RequestType;
            worksheet.Cell(row, 3).Value = item.EmployeeName;
            worksheet.Cell(row, 4).Value = item.EmployeeCode;
            worksheet.Cell(row, 5).Value = item.Detail;
            worksheet.Cell(row, 6).Value =
                item.SubmittedAt.ToString("dd/MM/yyyy HH:mm");
            worksheet.Cell(row, 7).Value = item.ProcessedBy;
            worksheet.Cell(row, 8).Value =
                item.ProcessedAt.ToString("dd/MM/yyyy HH:mm");
            worksheet.Cell(row, 9).Value =
                item.Status == "approved" ? "Đã phê duyệt" : "Đã từ chối";
            worksheet.Cell(row, 10).Value = item.ApprovalNote ?? "";

            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var fileName =
            $"LichSuPheDuyet_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }


    // =========================================================
    // HÀM DÙNG CHUNG: LẤY DỮ LIỆU LỊCH SỬ PHÊ DUYỆT
    // =========================================================

    private async Task<List<MBA_ApprovalHistoryRow>>
        GetApprovalHistoryRowsAsync(
            string? keyword,
            string? type,
            string? status,
            string? month)
    {
        var rows = new List<MBA_ApprovalHistoryRow>();

        // 1. Lịch sử xử lý đơn nghỉ phép
        var leaveRequests = await _context.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Where(x =>
                x.ApprovedAt != null &&
                (x.Status == "Approved" || x.Status == "Rejected"))
            .ToListAsync();

        rows.AddRange(leaveRequests.Select(x => new MBA_ApprovalHistoryRow
        {
            Id = x.LeaveRequestId,
            Type = "leave",
            EmployeeName = x.Employee.FullName,
            EmployeeCode = x.Employee.EmployeeCode,
            RequestType = "Nghỉ phép",
            SubmittedAt = x.CreatedAt,
            ProcessorUserId = x.ApprovedByUserId,
            ProcessedAt = x.ApprovedAt!.Value,
            Status = NormalizeApprovalStatus(x.Status),
            Detail =
                $"Nghỉ {x.LeaveType}: {x.StartDate:dd/MM/yyyy} - " +
                $"{x.EndDate:dd/MM/yyyy}. Lý do: {x.Reason}",
            ApprovalNote = x.ApprovalNote
        }));

        // 2. Lịch sử xử lý yêu cầu điều chỉnh chấm công
        var attendanceRequests =
            await _context.AttendanceAdjustmentRequests
                .AsNoTracking()
                .Include(x => x.Employee)
                .Where(x =>
                    x.ProcessedAt != null &&
                    (x.Status == "Approved" || x.Status == "Rejected"))
                .ToListAsync();

        rows.AddRange(attendanceRequests.Select(x =>
            new MBA_ApprovalHistoryRow
            {
                Id = x.AdjustmentRequestId,
                Type = "attendance",
                EmployeeName = x.Employee.FullName,
                EmployeeCode = x.Employee.EmployeeCode,
                RequestType = "Điều chỉnh chấm công",
                SubmittedAt = x.CreatedAt,
                ProcessorUserId = x.ProcessedByUserId,
                ProcessedAt = x.ProcessedAt!.Value,
                Status = NormalizeApprovalStatus(x.Status),
                Detail = BuildAttendanceAdjustmentContent(x) +
                         $". Lý do: {x.Reason}",
                ApprovalNote = x.ApprovalNote
            }));

        // 3. Lấy tên tài khoản người xử lý từ Identity
        var userIds = rows
            .Select(x => x.ProcessorUserId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .Distinct()
            .ToList();

        var users = await _context.Users
            .AsNoTracking()
            .Where(x => userIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                DisplayName = x.UserName ?? x.Email ?? x.Id
            })
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName);

        foreach (var item in rows)
        {
            item.ProcessedBy =
                item.ProcessorUserId != null &&
                users.TryGetValue(item.ProcessorUserId, out var name)
                    ? name
                    : "Không xác định";
        }

        // 4. Lọc theo loại yêu cầu
        if (!string.IsNullOrWhiteSpace(type))
        {
            rows = rows
                .Where(x => string.Equals(
                    x.Type, type,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 5. Lọc theo kết quả
        if (!string.IsNullOrWhiteSpace(status))
        {
            rows = rows
                .Where(x => string.Equals(
                    x.Status, status,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 6. Tìm theo tên hoặc mã nhân viên
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            rows = rows
                .Where(x =>
                    x.EmployeeName.Contains(
                        keyword, StringComparison.OrdinalIgnoreCase) ||
                    x.EmployeeCode.Contains(
                        keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // 7. Lọc theo tháng xử lý
        if (!string.IsNullOrWhiteSpace(month) &&
            DateTime.TryParseExact(
                month,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var selectedMonth))
        {
            var start = new DateTime(
                selectedMonth.Year, selectedMonth.Month, 1);

            var end = start.AddMonths(1);

            rows = rows
                .Where(x =>
                    x.ProcessedAt >= start &&
                    x.ProcessedAt < end)
                .ToList();
        }

        return rows
            .OrderByDescending(x => x.ProcessedAt)
            .ToList();
    }


    // =========================
    // API: DANH SÁCH NHÂN VIÊN
    // GET /HR/EmployeesData
    // =========================

    [HttpGet]
    public async Task<IActionResult> EmployeesData(
        string? keyword,
        int? departmentId,
        string? status)
    {
        var query = _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .AsQueryable();

        // Tìm theo mã, họ tên, email hoặc số điện thoại
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(e =>
                e.EmployeeCode.Contains(keyword) ||
                e.FullName.Contains(keyword) ||
                (e.Email != null && e.Email.Contains(keyword)) ||
                (e.Phone != null && e.Phone.Contains(keyword)));
        }

        // Lọc phòng ban
        if (departmentId.HasValue)
        {
            query = query.Where(e =>
                e.DepartmentId == departmentId.Value);
        }

        // Lọc trạng thái
        if (string.Equals(status, "active",
                StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => e.IsActive);
        }
        else if (string.Equals(status, "inactive",
                     StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => !e.IsActive);
        }

        var employees = await query
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                id = e.EmployeeId,
                code = e.EmployeeCode,
                name = e.FullName,
                email = e.Email,
                phone = e.Phone,
                birthDate = e.DateOfBirth,
                gender = e.Gender,
                address = e.Address,
                startDate = e.HireDate,
                departmentId = e.DepartmentId,
                department = e.Department != null
                    ? e.Department.DepartmentName
                    : "Chưa phân công",
                positionId = e.PositionId,
                position = e.Position != null
                    ? e.Position.PositionName
                    : "Chưa phân công",
                status = e.IsActive ? "active" : "inactive"
            })
            .ToListAsync();

        // Thống kê toàn bộ nhân viên, không phụ thuộc bộ lọc
        var total = await _context.Employees.CountAsync();

        var active = await _context.Employees
            .CountAsync(e => e.IsActive);

        var inactive = total - active;

        var today = DateTime.Today;
        var firstDayOfMonth = new DateTime(
            today.Year, today.Month, 1);

        var newEmployees = await _context.Employees
            .CountAsync(e => e.HireDate >= firstDayOfMonth &&
                             e.HireDate < firstDayOfMonth.AddMonths(1));

        return Json(new
        {
            success = true,
            data = employees,
            statistics = new
            {
                total,
                active,
                inactive,
                newEmployees
            }
        });
    }


    // =========================
    // API: DANH MỤC PHÒNG BAN
    // VÀ CHỨC VỤ
    // GET /HR/EmployeeLookups
    // =========================

    [HttpGet]
    public async Task<IActionResult> EmployeeLookups()
    {
        var departments = await _context.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .Select(d => new
            {
                id = d.DepartmentId,
                code = d.DepartmentCode,
                name = d.DepartmentName
            })
            .ToListAsync();

        var positions = await _context.Positions
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.PositionName)
            .Select(p => new
            {
                id = p.PositionId,
                code = p.PositionCode,
                name = p.PositionName
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            departments,
            positions
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(
        [FromBody] MBA_CreateEmployeeRequest model)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ.",
                errors
            });
        }

        var employeeCode = model.EmployeeCode.Trim();

        // Kiểm tra mã nhân viên
        var codeExists = await _context.Employees
            .AnyAsync(e => e.EmployeeCode == employeeCode);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã nhân viên đã tồn tại."
            });
        }

        // Kiểm tra phòng ban
        if (model.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d => d.DepartmentId == model.DepartmentId.Value
                            && d.IsActive);

            if (!departmentExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Phòng ban không hợp lệ."
                });
            }
        }

        // Kiểm tra chức vụ
        if (model.PositionId.HasValue)
        {
            var positionExists = await _context.Positions
                .AnyAsync(p => p.PositionId == model.PositionId.Value
                            && p.IsActive);

            if (!positionExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chức vụ không hợp lệ."
                });
            }
        }

        // Kiểm tra ngày sinh
        if (model.DateOfBirth.HasValue &&
            model.DateOfBirth.Value.Date > DateTime.Today)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày sinh không được lớn hơn ngày hiện tại."
            });
        }

        var employee = new MBAEmployee
        {
            EmployeeCode = employeeCode,
            FullName = model.FullName.Trim(),
            DateOfBirth = model.DateOfBirth,
            Gender = model.Gender?.Trim(),
            Phone = model.Phone?.Trim(),
            Email = model.Email?.Trim(),
            Address = model.Address?.Trim(),
            HireDate = model.HireDate.Date,
            DepartmentId = model.DepartmentId,
            PositionId = model.PositionId,
            IsActive = model.IsActive,
            UserId = null
        };

        _context.Employees.Add(employee);
         AddHrAuditLog(
            "Thêm nhân viên",
            "Employee",
            employeeCode,
            $"Đã tạo hồ sơ nhân viên {employee.FullName} ({employeeCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Thêm nhân viên thành công.",
            employeeId = employee.EmployeeId
        });
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEmployee(
    int id,
    [FromBody] MBA_UpdateEmployeeRequest model)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ.",
                errors
            });
        }

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.EmployeeId == id);

        if (employee == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy nhân viên."
            });
        }

        var employeeCode = model.EmployeeCode.Trim();

        var codeExists = await _context.Employees
            .AnyAsync(e =>
                e.EmployeeCode == employeeCode &&
                e.EmployeeId != id);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã nhân viên đã được sử dụng."
            });
        }

        if (model.DepartmentId.HasValue)
        {
            var departmentExists = await _context.Departments
                .AnyAsync(d =>
                    d.DepartmentId == model.DepartmentId.Value &&
                    d.IsActive);

            if (!departmentExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Phòng ban không hợp lệ."
                });
            }
        }

        if (model.PositionId.HasValue)
        {
            var positionExists = await _context.Positions
                .AnyAsync(p =>
                    p.PositionId == model.PositionId.Value &&
                    p.IsActive);

            if (!positionExists)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chức vụ không hợp lệ."
                });
            }
        }

        if (model.DateOfBirth.HasValue &&
            model.DateOfBirth.Value.Date > DateTime.Today)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày sinh không được lớn hơn ngày hiện tại."
            });
        }

        employee.EmployeeCode = employeeCode;
        employee.FullName = model.FullName.Trim();
        employee.DateOfBirth = model.DateOfBirth;
        employee.Gender = model.Gender?.Trim();
        employee.Phone = model.Phone?.Trim();
        employee.Email = model.Email?.Trim();
        employee.Address = model.Address?.Trim();
        employee.HireDate = model.HireDate.Date;
        employee.DepartmentId = model.DepartmentId;
        employee.PositionId = model.PositionId;
        employee.IsActive = model.IsActive;

        employee.PositionId = model.PositionId;
        employee.IsActive = model.IsActive;

        AddHrAuditLog(
            "Cập nhật nhân viên",
            "Employee",
            employee.EmployeeId.ToString(),
            $"Đã cập nhật hồ sơ nhân viên {employee.FullName} ({employee.EmployeeCode}).");

        await _context.SaveChangesAsync();
       

        return Ok(new
        {
            success = true,
            message = "Cập nhật thông tin nhân viên thành công."
        });
    }
    // =========================
    // API: THAY ĐỔI TRẠNG THÁI NHÂN VIÊN
    // POST /HR/ToggleEmployeeStatus/{id}
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleEmployeeStatus(int id)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.EmployeeId == id);

        if (employee == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy nhân viên."
            });
        }

        employee.IsActive = !employee.IsActive;

        AddHrAuditLog(
            employee.IsActive ? "Khôi phục nhân viên" : "Cho nhân viên nghỉ việc",
            "Employee",
            employee.EmployeeId.ToString(),
            $"Đã {(employee.IsActive ? "khôi phục" : "chuyển nghỉ việc")} nhân viên {employee.FullName} ({employee.EmployeeCode}).");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            isActive = employee.IsActive,
            message = employee.IsActive
                ? "Đã khôi phục nhân viên thành công."
                : "Đã chuyển nhân viên sang trạng thái nghỉ việc."
        });
    }
    // =========================
    // API: CẤP QR TOKEN CÁ NHÂN
    // POST /HR/IssueEmployeeQrToken
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IssueEmployeeQrToken(int employeeId)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == employeeId &&
                e.IsActive);

        if (employee == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy nhân viên hoặc nhân viên đã nghỉ việc."
            });
        }

        // Thu hồi token cũ còn hiệu lực
        var oldTokens = await _context.EmployeeQrTokens
            .Where(t => t.EmployeeId == employeeId && t.IsActive)
            .ToListAsync();

        foreach (var oldToken in oldTokens)
        {
            oldToken.IsActive = false;
            oldToken.RevokedAt = DateTime.UtcNow;
        }

        // Sinh token ngẫu nhiên 256-bit
        var tokenBytes = RandomNumberGenerator.GetBytes(32);

        var token = Convert.ToBase64String(tokenBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        // Chỉ lưu SHA-256 hash vào database
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token))
        );

        var qrToken = new MBAEmployeeQrToken
        {
            EmployeeId = employeeId,
            TokenHash = tokenHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.EmployeeQrTokens.Add(qrToken);

        await _context.SaveChangesAsync();

        // Token gốc chỉ trả về một lần để tạo QR
        // Tạo ảnh QR từ token
        using var qrGenerator = new QRCodeGenerator();

        using var qrCodeData = qrGenerator.CreateQrCode(
            token,
            QRCodeGenerator.ECCLevel.Q
        );

        var qrCode = new PngByteQRCode(qrCodeData);

        byte[] qrBytes = qrCode.GetGraphic(20);

        var qrImage = Convert.ToBase64String(qrBytes);

        return Ok(new
        {
            success = true,
            message = "Cấp mã QR cá nhân thành công.",
            employeeCode = employee.EmployeeCode,
            employeeName = employee.FullName,
            qrImage = $"data:image/png;base64,{qrImage}"
        });
    }
    // =========================
    // API: XÁC THỰC QR NHÂN VIÊN
    // POST /HR/ValidateEmployeeQrToken
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateEmployeeQrToken(
        [FromForm] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new
            {
                success = false,
                message = "Không nhận được dữ liệu QR."
            });
        }

        token = token.Trim();

        // Tạo SHA-256 hash từ mã QR nhận được
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)
            )
        );

        // Tìm token còn hiệu lực và lấy thông tin nhân viên
        var qrToken = await _context.EmployeeQrTokens
            .AsNoTracking()
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t =>
                t.TokenHash == tokenHash &&
                t.IsActive);

        if (qrToken == null || !qrToken.Employee.IsActive)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Mã QR không hợp lệ hoặc đã bị thu hồi."
            });
        }

        return Ok(new
        {
            success = true,
            message = "Xác thực QR thành công.",
            employee = new
            {
                employeeId = qrToken.Employee.EmployeeId,
                employeeCode = qrToken.Employee.EmployeeCode,
                employeeName = qrToken.Employee.FullName
            }
        });
    }
    // =============================================
    // API: XỬ LÝ CHẤM CÔNG BẰNG QR CÁ NHÂN
    // POST /HR/ProcessAttendanceQr
    // =============================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessAttendanceQr(
        [FromForm] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new
            {
                success = false,
                message = "Không nhận được mã QR."
            });
        }

        token = token.Trim();

        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(token))
        );

        // 1. Xác thực QR cá nhân
        var qrToken = await _context.EmployeeQrTokens
            .AsNoTracking()
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t =>
                t.TokenHash == tokenHash &&
                t.IsActive);

        if (qrToken == null || !qrToken.Employee.IsActive)
        {
            return Unauthorized(new
            {
                success = false,
                message = "QR không hợp lệ hoặc đã bị thu hồi."
            });
        }

        var employeeId = qrToken.EmployeeId;
        var now = DateTime.Now;
        var workDate = DateOnly.FromDateTime(now);

        // 2. Tìm lịch làm việc hôm nay
        var schedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Shift)
            .Where(s =>
                s.EmployeeId == employeeId &&
                s.WorkDate == workDate &&
                s.IsActive &&
                s.Shift.IsActive)
            .ToListAsync();

        if (!schedules.Any())
        {
            return BadRequest(new
            {
                success = false,
                message = "Hôm nay bạn không có lịch làm việc."
            });
        }


        // 3. Xác định ca hiện tại
        var matchingSchedules = schedules
            .Where(s =>
            {
                var start = s.WorkDate.ToDateTime(
                    TimeOnly.FromTimeSpan(s.Shift.StartTime)
                );

                var end = s.WorkDate.ToDateTime(
                    TimeOnly.FromTimeSpan(s.Shift.EndTime)
                );

                if (s.Shift.IsOvernight)
                    end = end.AddDays(1);

                return now >= start && now <= end;
            })
            .ToList();

        // Không có ca phù hợp với thời điểm quét
        if (!matchingSchedules.Any())
        {
            return BadRequest(new
            {
                success = false,
                message = "Hiện không nằm trong thời gian của ca làm việc."
            });
        }

        // Có nhiều ca trùng khung giờ: không tự chọn bừa
        if (matchingSchedules.Count > 1)
        {
            return BadRequest(new
            {
                success = false,
                message = "Lịch làm việc đang bị trùng ca. Vui lòng liên hệ bộ phận HR."
            });
        }

        var currentSchedule = matchingSchedules.Single();


        // 4. Tạo mã phiên theo ngày và ca
        var sessionCode =
            $"ATT-{currentSchedule.WorkDate:yyyyMMdd}-{currentSchedule.ShiftId}";

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable
            );

        try
        {
            // 5. Lấy hoặc tạo phiên chấm công
            var session = await _context.QrAttendanceSessions
                .FirstOrDefaultAsync(s =>
                    s.SessionCode == sessionCode);

            if (session == null)
            {
                var sessionStart = currentSchedule.WorkDate.ToDateTime(
                   TimeOnly.FromTimeSpan(currentSchedule.Shift.StartTime)
               );

                var sessionEnd = currentSchedule.WorkDate.ToDateTime(
                    TimeOnly.FromTimeSpan(currentSchedule.Shift.EndTime)
                );

                if (currentSchedule.Shift.IsOvernight)
                    sessionEnd = sessionEnd.AddDays(1);

                session = new MBAQrAttendanceSession
                {
                    SessionCode = sessionCode,
                    StartTime = sessionStart,
                    EndTime = sessionEnd,
                    IsActive = true,
                    CreatedAt = now
                };

                _context.QrAttendanceSessions.Add(session);

                await _context.SaveChangesAsync();
            }

            if (!session.IsActive)
            {
                await transaction.RollbackAsync();

                return BadRequest(new
                {
                    success = false,
                    message = "Phiên chấm công đã đóng."
                });
            }

            // 6. Tìm bản ghi của nhân viên trong phiên
            var record = await _context.AttendanceRecords
                .FirstOrDefaultAsync(a =>
                    a.EmployeeId == employeeId &&
                    a.QrAttendanceSessionId ==
                        session.QrAttendanceSessionId);

            string action;
            string message;

            if (record == null)
            {
                // LƯỢT 1: CHECK-IN
                var shiftStart = currentSchedule.WorkDate.ToDateTime(
                     TimeOnly.FromTimeSpan(currentSchedule.Shift.StartTime)
                );

                if (currentSchedule.Shift.IsOvernight &&
                    now.TimeOfDay < currentSchedule.Shift.StartTime)
                {
                    shiftStart = shiftStart.AddDays(1);
                }

                var lateMinutes = Math.Max(
                    0,
                    (int)Math.Floor(
                        (now - shiftStart).TotalMinutes
                    ) - currentSchedule.Shift.LateGraceMinutes
                );

                record = new MBAAttendanceRecord
                {
                    EmployeeId = employeeId,
                    QrAttendanceSessionId =
                        session.QrAttendanceSessionId,

                    CheckInTime = now,
                    CheckOutTime = null,

                    LateMinutes = lateMinutes,
                    EarlyLeaveMinutes = 0,
                    OvertimeMinutes = 0,

                    CreatedAt = now
                };

                _context.AttendanceRecords.Add(record);

                action = "checkin";
                message = "Chấm công vào ca thành công.";
            }
            else if (record.CheckOutTime == null)
            {
                // LƯỢT 2: CHECK-OUT
                record.CheckOutTime = now;

                var shiftEnd = currentSchedule.WorkDate.ToDateTime(
                   TimeOnly.FromTimeSpan(currentSchedule.Shift.EndTime)
               );

                if (currentSchedule.Shift.IsOvernight)
                    shiftEnd = shiftEnd.AddDays(1);

                record.EarlyLeaveMinutes = Math.Max(
                    0,
                    (int)Math.Floor(
                        (shiftEnd - now).TotalMinutes
                    ) - currentSchedule.Shift.EarlyLeaveGraceMinutes
                );

                record.OvertimeMinutes = Math.Max(
                    0,
                    (int)Math.Floor(
                        (now - shiftEnd).TotalMinutes
                    )
                );

                action = "checkout";
                message = "Chấm công ra ca thành công.";
            }
            else
            {
                // LƯỢT 3: TỪ CHỐI
                await transaction.RollbackAsync();

                return BadRequest(new
                {
                    success = false,
                    action = "completed",
                    message = "Bạn đã hoàn thành chấm công ca này."
                });
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return Ok(new
            {
                success = true,
                action,
                message,

                employee = new
                {
                    employeeId = qrToken.Employee.EmployeeId,
                    employeeCode = qrToken.Employee.EmployeeCode,
                    employeeName = qrToken.Employee.FullName
                },

                shift = new
                {
                    shiftId = currentSchedule.ShiftId,
                    shiftName = currentSchedule.Shift.ShiftName
                },

                checkInTime = record.CheckInTime,
                checkOutTime = record.CheckOutTime
            });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                success = false,
                message = "Dữ liệu chấm công vừa được cập nhật. Vui lòng quét lại."
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // =========================
    // EXPORT DANH SÁCH NHÂN VIÊN EXCEL
    // GET /HR/ExportEmployees
    // =========================

    [HttpGet]
    public async Task<IActionResult> ExportEmployees(
        string? keyword,
        int? departmentId,
        string? status)
    {
        var query = _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .AsQueryable();

        // Tìm kiếm
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(e =>
                e.EmployeeCode.Contains(keyword) ||
                e.FullName.Contains(keyword) ||
                (e.Email != null && e.Email.Contains(keyword)) ||
                (e.Phone != null && e.Phone.Contains(keyword)));
        }

        // Lọc phòng ban
        if (departmentId.HasValue)
        {
            query = query.Where(e =>
                e.DepartmentId == departmentId.Value);
        }

        // Lọc trạng thái
        if (string.Equals(status, "active",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => e.IsActive);
        }
        else if (string.Equals(status, "inactive",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(e => !e.IsActive);
        }

        var employees = await query
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Danh sách nhân viên");

        // Tiêu đề cột
        string[] headers =
        {
        "Mã nhân viên",
        "Họ tên",
        "Email",
        "Số điện thoại",
        "Phòng ban",
        "Chức vụ",
        "Ngày vào làm",
        "Trạng thái"
    };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        // Định dạng tiêu đề
        var headerRange = worksheet.Range(1, 1, 1, headers.Length);

        headerRange.Style.Font.Bold = true;
        headerRange.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        // Dữ liệu nhân viên
        for (int i = 0; i < employees.Count; i++)
        {
            var emp = employees[i];
            int row = i + 2;

            worksheet.Cell(row, 1).Value = emp.EmployeeCode;
            worksheet.Cell(row, 2).Value = emp.FullName;
            worksheet.Cell(row, 3).Value = emp.Email ?? "";
            worksheet.Cell(row, 4).Value = emp.Phone ?? "";
            worksheet.Cell(row, 5).Value =
                emp.Department?.DepartmentName ?? "Chưa phân công";
            worksheet.Cell(row, 6).Value =
                emp.Position?.PositionName ?? "Chưa phân công";
            worksheet.Cell(row, 7).Value = emp.HireDate;
            worksheet.Cell(row, 8).Value =
                emp.IsActive ? "Đang làm việc" : "Đã nghỉ việc";
        }

        // Định dạng ngày tháng
        worksheet.Column(7).Style.DateFormat.Format = "dd/MM/yyyy";

        // Tự động căn độ rộng cột
        worksheet.Columns().AdjustToContents();

        // Kẻ viền bảng
        if (employees.Count > 0)
        {
            var dataRange = worksheet.Range(
                1, 1, employees.Count + 1, headers.Length);

            dataRange.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            dataRange.Style.Border.InsideBorder =
                XLBorderStyleValues.Thin;
        }

        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "DanhSachNhanVien.xlsx"
        );
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        var department = await _context.Departments
            .FirstOrDefaultAsync(d => d.DepartmentId == id);

        if (department == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy phòng ban."
            });
        }

        // Không cho xóa nếu phòng ban còn nhân viên
        var hasEmployees = await _context.Employees
            .AnyAsync(e => e.DepartmentId == id);

        if (hasEmployees)
        {
            return Conflict(new
            {
                success = false,
                message = "Phòng ban đang có nhân viên. Không thể xóa. Hãy chuyển phòng ban sang trạng thái Ngừng hoạt động nếu không còn sử dụng."
            });
        }

        _context.Departments.Remove(department);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Xóa phòng ban thành công."
        });
    }

    // ==========================================
    // ATTENDANCE: DANH SÁCH QUY TẮC VI PHẠM
    // GET /HR/AttendanceViolationRulesData
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> AttendanceViolationRulesData(
        string? violationType,
        string? status)
    {
        var query = _context.AttendanceViolationRules
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(violationType))
        {
            query = query.Where(r => r.ViolationType == violationType);
        }

        if (string.Equals(status, "active",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.IsActive);
        }
        else if (string.Equals(status, "inactive",
            StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => !r.IsActive);
        }

        var rules = await query
            .OrderBy(r => r.ViolationType)
            .ThenBy(r => r.MinMinutes)
            .Select(r => new
            {
                id = r.RuleId,
                code = r.RuleCode,
                name = r.RuleName,
                violationType = r.ViolationType,
                minMinutes = r.MinMinutes,
                maxMinutes = r.MaxMinutes,
                assessmentPercent = r.AssessmentPercent,
                description = r.Description,
                isActive = r.IsActive,
                effectiveFrom = r.EffectiveFrom,
                effectiveTo = r.EffectiveTo,
                createdAt = r.CreatedAt
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = rules,
            total = rules.Count
        });
    }

    // =========================
    // API: LỊCH SỬ VI PHẠM CHẤM CÔNG
    // GET /HR/AttendanceViolationHistoryData
    // =========================

    [HttpGet]
    public async Task<IActionResult> AttendanceViolationHistoryData(
        string? month,
        int? employeeId,
        string? violationType,
        string? status)
    {
        var query = _context.AttendanceViolationRecords
            .AsNoTracking()
            .AsQueryable();

        // Lọc theo tháng
        if (!string.IsNullOrWhiteSpace(month)
            && DateTime.TryParse(month + "-01", out var monthStart))
        {
            var start = new DateTime(
                monthStart.Year,
                monthStart.Month,
                1);

            var end = start.AddMonths(1);

            query = query.Where(x =>
                x.ViolationDate >= start &&
                x.ViolationDate < end);
        }

        // Lọc theo nhân viên
        if (employeeId.HasValue)
        {
            query = query.Where(x =>
                x.EmployeeId == employeeId.Value);
        }

        // Lọc theo loại vi phạm
        if (!string.IsNullOrWhiteSpace(violationType))
        {
            query = query.Where(x =>
                x.ViolationType == violationType);
        }

        // Lọc theo trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x =>
                x.Status == status);
        }

        var records = await query
            .OrderByDescending(x => x.ViolationDate)
            .Select(x => new
            {
                id = x.AttendanceViolationRecordId,

                employeeId = x.EmployeeId,
                employeeCode = x.Employee.EmployeeCode,
                employeeName = x.Employee.FullName,

                violationDate = x.ViolationDate,

                violationType = x.ViolationType,
                violationMinutes = x.ViolationMinutes,

                ruleCode = x.RuleCodeSnapshot,
                ruleName = x.RuleNameSnapshot,

                assessmentPercent = x.AssessmentPercentSnapshot,

                status = x.Status,
                notes = x.Notes,

                confirmedAt = x.ConfirmedAt,
                createdAt = x.CreatedAt
            })
            .ToListAsync();

        // Danh sách nhân viên đã từng có vi phạm
        var employees = await _context.AttendanceViolationRecords
            .AsNoTracking()
            .Select(x => new
            {
                id = x.EmployeeId,
                code = x.Employee.EmployeeCode,
                name = x.Employee.FullName
            })
            .Distinct()
            .OrderBy(x => x.code)
            .ToListAsync();

        return Json(new
        {
            success = true,

            data = records,

            employees,

            statistics = new
            {
                total = records.Count,

                late = records.Count(x =>
                    x.violationType == "Late"),

                earlyLeave = records.Count(x =>
                    x.violationType == "EarlyLeave"),

                missingCheckOut = records.Count(x =>
                    x.violationType == "MissingCheckOut")
            }
        });
    }

    // ==========================================
    // ATTENDANCE: THÊM QUY TẮC VI PHẠM
    // POST /HR/CreateAttendanceViolationRule
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAttendanceViolationRule(
        [FromBody] MBA_AttendanceViolationRuleRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ."
            });
        }

        var ruleCode = model.RuleCode.Trim().ToUpperInvariant();
        var ruleName = model.RuleName.Trim();
        var violationType = model.ViolationType.Trim();

        if (!IsValidViolationType(violationType))
        {
            return BadRequest(new
            {
                success = false,
                message = "Loại vi phạm không hợp lệ."
            });
        }

        if (string.IsNullOrWhiteSpace(ruleCode) ||
            string.IsNullOrWhiteSpace(ruleName))
        {
            return BadRequest(new
            {
                success = false,
                message = "Mã và tên quy tắc không được để trống."
            });
        }

        if (model.MaxMinutes.HasValue &&
            model.MaxMinutes.Value < model.MinMinutes)
        {
            return BadRequest(new
            {
                success = false,
                message = "Thời gian kết thúc phải lớn hơn hoặc bằng thời gian bắt đầu."
            });
        }

        if (model.EffectiveTo.HasValue &&
            model.EffectiveTo.Value < model.EffectiveFrom)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày kết thúc hiệu lực không được trước ngày bắt đầu."
            });
        }

        var codeExists = await _context.AttendanceViolationRules
            .AnyAsync(r => r.RuleCode == ruleCode);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã quy tắc đã tồn tại."
            });
        }

        var rule = new MBAAttendanceViolationRule
        {
            ViolationType = violationType,
            RuleCode = ruleCode,
            RuleName = ruleName,
            MinMinutes = model.MinMinutes,
            MaxMinutes = model.MaxMinutes,
            AssessmentPercent = model.AssessmentPercent,
            Description = model.Description?.Trim(),
            IsActive = model.IsActive,
            EffectiveFrom = model.EffectiveFrom,
            EffectiveTo = model.EffectiveTo,
            CreatedAt = DateTime.UtcNow
        };

        _context.AttendanceViolationRules.Add(rule);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Thêm quy tắc vi phạm thành công.",
            ruleId = rule.RuleId
        });
    }

    // ==========================================
    // ATTENDANCE: CẬP NHẬT QUY TẮC VI PHẠM
    // POST /HR/UpdateAttendanceViolationRule
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAttendanceViolationRule(
        [FromBody] MBA_AttendanceViolationRuleRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu không hợp lệ."
            });
        }

        var rule = await _context.AttendanceViolationRules
            .FirstOrDefaultAsync(r => r.RuleId == model.RuleId);

        if (rule == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy quy tắc vi phạm."
            });
        }

        var ruleCode = model.RuleCode.Trim().ToUpperInvariant();
        var ruleName = model.RuleName.Trim();
        var violationType = model.ViolationType.Trim();

        if (!IsValidViolationType(violationType))
        {
            return BadRequest(new
            {
                success = false,
                message = "Loại vi phạm không hợp lệ."
            });
        }

        if (string.IsNullOrWhiteSpace(ruleCode) ||
            string.IsNullOrWhiteSpace(ruleName))
        {
            return BadRequest(new
            {
                success = false,
                message = "Mã và tên quy tắc không được để trống."
            });
        }

        if (model.MaxMinutes.HasValue &&
            model.MaxMinutes.Value < model.MinMinutes)
        {
            return BadRequest(new
            {
                success = false,
                message = "Thời gian kết thúc phải lớn hơn hoặc bằng thời gian bắt đầu."
            });
        }

        if (model.EffectiveTo.HasValue &&
            model.EffectiveTo.Value < model.EffectiveFrom)
        {
            return BadRequest(new
            {
                success = false,
                message = "Ngày kết thúc hiệu lực không được trước ngày bắt đầu."
            });
        }

        var codeExists = await _context.AttendanceViolationRules
            .AnyAsync(r =>
                r.RuleCode == ruleCode &&
                r.RuleId != model.RuleId);

        if (codeExists)
        {
            return Conflict(new
            {
                success = false,
                message = "Mã quy tắc đã được sử dụng."
            });
        }

        rule.ViolationType = violationType;
        rule.RuleCode = ruleCode;
        rule.RuleName = ruleName;
        rule.MinMinutes = model.MinMinutes;
        rule.MaxMinutes = model.MaxMinutes;
        rule.AssessmentPercent = model.AssessmentPercent;
        rule.Description = model.Description?.Trim();
        rule.IsActive = model.IsActive;
        rule.EffectiveFrom = model.EffectiveFrom;
        rule.EffectiveTo = model.EffectiveTo;
        rule.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Cập nhật quy tắc vi phạm thành công."
        });
    }

    // ==========================================
    // ATTENDANCE: BẬT / TẮT QUY TẮC VI PHẠM
    // POST /HR/ToggleAttendanceViolationRule/{id}
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAttendanceViolationRule(int id)
    {
        var rule = await _context.AttendanceViolationRules
            .FirstOrDefaultAsync(r => r.RuleId == id);

        if (rule == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy quy tắc vi phạm."
            });
        }

        rule.IsActive = !rule.IsActive;
        rule.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            isActive = rule.IsActive,
            message = rule.IsActive
                ? "Đã kích hoạt quy tắc."
                : "Đã ngừng kích hoạt quy tắc."
        });
    }

    // ==========================================
    // KIỂM TRA LOẠI VI PHẠM
    // ==========================================

    private static bool IsValidViolationType(string type)
    {
        return type is "Late"
            or "EarlyLeave"
            or "MissingCheckOut";
    }
    // =========================================================
    // API: QUẢN LÝ PHÊ DUYỆT
    // =========================================================

    // GET: /HR/ApprovalsData
    [HttpGet]
    public async Task<IActionResult> ApprovalsData()
    {
        var leaveRequests = await _context.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var attendanceRequests = await _context.AttendanceAdjustmentRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var data = new List<object>();

        // Yêu cầu nghỉ phép
        data.AddRange(leaveRequests.Select(x => (object)new
        {
            id = x.LeaveRequestId,
            type = "leave",
            name = x.Employee.FullName,
            code = x.Employee.EmployeeCode,
            content = $"Xin nghỉ {x.LeaveType}: {x.StartDate:dd/MM/yyyy} - {x.EndDate:dd/MM/yyyy}",
            date = x.CreatedAt.ToString("yyyy-MM-dd"),
            note = x.Reason,
            status = NormalizeApprovalStatus(x.Status),
            startDate = x.StartDate.ToString("yyyy-MM-dd"),
            endDate = x.EndDate.ToString("yyyy-MM-dd"),
            leaveType = x.LeaveType,
            approvalNote = x.ApprovalNote
        }));

        // Yêu cầu điều chỉnh chấm công
        data.AddRange(attendanceRequests.Select(x => (object)new
        {
            id = x.AdjustmentRequestId,
            type = "attendance",
            name = x.Employee.FullName,
            code = x.Employee.EmployeeCode,
            content = BuildAttendanceAdjustmentContent(x),
            date = x.CreatedAt.ToString("yyyy-MM-dd"),
            note = x.Reason,
            status = NormalizeApprovalStatus(x.Status),
            attendanceRecordId = x.AttendanceRecordId,
            originalCheckInTime = x.OriginalCheckInTime,
            originalCheckOutTime = x.OriginalCheckOutTime,
            requestedCheckInTime = x.RequestedCheckInTime,
            requestedCheckOutTime = x.RequestedCheckOutTime,
            approvalNote = x.ApprovalNote
        }));

        return Ok(new
        {
            success = true,
            data = data.OrderByDescending(x =>
                x switch
                {
                    var item when item.GetType().GetProperty("date") != null
                        => item.GetType().GetProperty("date")?.GetValue(item)?.ToString(),
                    _ => null
                }).ToList(),

            statistics = new
            {
                total = leaveRequests.Count + attendanceRequests.Count,

                pending = leaveRequests.Count(x =>
                    IsPendingApproval(x.Status))
                    + attendanceRequests.Count(x =>
                    IsPendingApproval(x.Status)),

                approved = leaveRequests.Count(x =>
                    NormalizeApprovalStatus(x.Status) == "approved")
                    + attendanceRequests.Count(x =>
                    NormalizeApprovalStatus(x.Status) == "approved"),

                rejected = leaveRequests.Count(x =>
                    NormalizeApprovalStatus(x.Status) == "rejected")
                    + attendanceRequests.Count(x =>
                    NormalizeApprovalStatus(x.Status) == "rejected")
            }
        });
    }

    // =========================================================
    // DUYỆT / TỪ CHỐI YÊU CẦU NGHỈ PHÉP
    // =========================================================

    // POST: /HR/ApproveLeaveRequest?id=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveLeaveRequest(
        int id,
        [FromBody] MBA_ApprovalDecisionRequest? model)
    {
        var request = await _context.LeaveRequests
            .FirstOrDefaultAsync(x => x.LeaveRequestId == id);

        if (request == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy yêu cầu nghỉ phép."
            });
        }

        if (!IsPendingApproval(request.Status))
        {
            return Conflict(new
            {
                success = false,
                message = "Yêu cầu này đã được xử lý trước đó."
            });
        }

        var userId = GetCurrentApprovalUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản HR."
            });
        }

        request.Status = "Approved";
        request.ApprovedByUserId = userId;
        request.ApprovedAt = DateTime.UtcNow;
        request.ApprovalNote = model?.Note?.Trim();

        AddHrAuditLog(
            "Duyệt nghỉ phép",
            "LeaveRequest",
            request.LeaveRequestId.ToString(),
            $"Đã duyệt đơn nghỉ phép của nhân viên ID {request.EmployeeId}.");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Đã phê duyệt yêu cầu nghỉ phép."
        });
    }

    // POST: /HR/RejectLeaveRequest?id=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectLeaveRequest(
        int id,
        [FromBody] MBA_ApprovalDecisionRequest? model)
    {
        var note = model?.Note?.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng nhập lý do từ chối."
            });
        }

        var request = await _context.LeaveRequests
            .FirstOrDefaultAsync(x => x.LeaveRequestId == id);

        if (request == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy yêu cầu nghỉ phép."
            });
        }

        if (!IsPendingApproval(request.Status))
        {
            return Conflict(new
            {
                success = false,
                message = "Yêu cầu này đã được xử lý trước đó."
            });
        }

        var userId = GetCurrentApprovalUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản HR."
            });
        }

        request.Status = "Rejected";
        request.ApprovedByUserId = userId;
        request.ApprovedAt = DateTime.UtcNow;
        request.ApprovalNote = note;

        AddHrAuditLog(
            "Từ chối nghỉ phép",
            "LeaveRequest",
            request.LeaveRequestId.ToString(),
            $"Đã từ chối đơn nghỉ phép của nhân viên ID {request.EmployeeId}. Lý do: {note}");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Đã từ chối yêu cầu nghỉ phép."
        });
    }

    // =========================================================
    // DUYỆT / TỪ CHỐI YÊU CẦU ĐIỀU CHỈNH CHẤM CÔNG
    // =========================================================

    // POST: /HR/ApproveAttendanceAdjustment?id=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAttendanceAdjustment(
        int id,
        [FromBody] MBA_ApprovalDecisionRequest? model)
    {
        var request = await _context.AttendanceAdjustmentRequests
            .Include(x => x.AttendanceRecord)
            .FirstOrDefaultAsync(x => x.AdjustmentRequestId == id);

        if (request == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy yêu cầu điều chỉnh chấm công."
            });
        }

        if (!IsPendingApproval(request.Status))
        {
            return Conflict(new
            {
                success = false,
                message = "Yêu cầu này đã được xử lý trước đó."
            });
        }

        if (request.AttendanceRecord == null ||
            request.AttendanceRecord.EmployeeId != request.EmployeeId)
        {
            return Conflict(new
            {
                success = false,
                message = "Bản ghi chấm công không hợp lệ."
            });
        }

        if (request.RequestedCheckOutTime.HasValue &&
            request.RequestedCheckOutTime.Value < request.RequestedCheckInTime)
        {
            return BadRequest(new
            {
                success = false,
                message = "Giờ ra không thể sớm hơn giờ vào."
            });
        }

        var userId = GetCurrentApprovalUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản HR."
            });
        }

        // Cập nhật bản ghi chấm công sau khi được duyệt.
        request.AttendanceRecord.CheckInTime =
            request.RequestedCheckInTime;

        request.AttendanceRecord.CheckOutTime =
            request.RequestedCheckOutTime;

        request.Status = "Approved";
        request.ProcessedByUserId = userId;
        request.ProcessedAt = DateTime.UtcNow;
        request.ApprovalNote = model?.Note?.Trim();

        AddHrAuditLog(
            "Duyệt điều chỉnh chấm công",
            "AttendanceAdjustmentRequest",
            request.AdjustmentRequestId.ToString(),
            $"Đã duyệt yêu cầu điều chỉnh chấm công của nhân viên ID {request.EmployeeId}.");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Đã phê duyệt và cập nhật chấm công."
        });
    }

    // POST: /HR/RejectAttendanceAdjustment?id=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectAttendanceAdjustment(
        int id,
        [FromBody] MBA_ApprovalDecisionRequest? model)
    {
        var note = model?.Note?.Trim();

        if (string.IsNullOrWhiteSpace(note))
        {
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng nhập lý do từ chối."
            });
        }

        var request = await _context.AttendanceAdjustmentRequests
            .FirstOrDefaultAsync(x => x.AdjustmentRequestId == id);

        if (request == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy yêu cầu điều chỉnh chấm công."
            });
        }

        if (!IsPendingApproval(request.Status))
        {
            return Conflict(new
            {
                success = false,
                message = "Yêu cầu này đã được xử lý trước đó."
            });
        }

        var userId = GetCurrentApprovalUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản HR."
            });
        }

        // Từ chối: không cập nhật MBAAttendanceRecord.
        request.Status = "Rejected";
        request.ProcessedByUserId = userId;
        request.ProcessedAt = DateTime.UtcNow;
        request.ApprovalNote = note;

        AddHrAuditLog(
            "Từ chối điều chỉnh chấm công",
            "AttendanceAdjustmentRequest",
            request.AdjustmentRequestId.ToString(),
            $"Đã từ chối yêu cầu điều chỉnh chấm công của nhân viên ID {request.EmployeeId}. Lý do: {note}");

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Đã từ chối yêu cầu điều chỉnh chấm công."
        });
    }

    private void AddHrAuditLog(
        string action,
        string entityName,
        string? entityId,
        string details)
    {
        var userId = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        var userName = User.Identity?.Name ?? "Tài khoản HR";

        _context.AuditLogs.Add(new MBAAuditlog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = $"{userName}: {details}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            CreatedAt = DateTime.UtcNow
        });
    }

    // =========================================================
    // CÁC HÀM HỖ TRỢ PHÊ DUYỆT
    // =========================================================

    private string? GetCurrentApprovalUserId()
    {
        return User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
    }

    private static bool IsPendingApproval(string? status)
    {
        return string.Equals(
            status,
            "Pending",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeApprovalStatus(string? status)
    {
        if (string.Equals(status, "Approved",
            StringComparison.OrdinalIgnoreCase))
            return "approved";

        if (string.Equals(status, "Rejected",
            StringComparison.OrdinalIgnoreCase))
            return "rejected";

        if (string.Equals(status, "Pending",
            StringComparison.OrdinalIgnoreCase))
            return "pending";

        return (status ?? string.Empty).ToLowerInvariant();
    }

    private static string BuildAttendanceAdjustmentContent(
        MBAAttendanceAdjustmentRequest request)
    {
        var checkIn =
            $"giờ vào {request.OriginalCheckInTime:HH:mm} → " +
            $"{request.RequestedCheckInTime:HH:mm}";

        var checkOut = string.Empty;

        if (request.OriginalCheckOutTime.HasValue ||
            request.RequestedCheckOutTime.HasValue)
        {
            var oldTime = request.OriginalCheckOutTime.HasValue
                ? request.OriginalCheckOutTime.Value.ToString("HH:mm")
                : "--:--";

            var newTime = request.RequestedCheckOutTime.HasValue
                ? request.RequestedCheckOutTime.Value.ToString("HH:mm")
                : "--:--";

            checkOut = $", giờ ra {oldTime} → {newTime}";
        }

        return
            $"Điều chỉnh chấm công ngày " +
            $"{request.OriginalCheckInTime:dd/MM/yyyy}: " +
            $"{checkIn}{checkOut}";
    }

}
