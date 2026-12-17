
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using ClosedXML.Excel;
namespace MBA_QuyThaiHR.Web.MBA_Controllers;

[Authorize(Roles = "Employee")]
public class MBA_EmployeeController : Controller
{
    private readonly ApplicationDbContext _context;

    public MBA_EmployeeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult mba_Index()
    {
        return View();
    }

    public IActionResult mba_Attendance()
    {
        return View();
    }

    public IActionResult mba_Leave()
    {
        return View();
    }

    // ==========================================
    // API: EMPLOYEE LEAVE DATA
    // GET /Employee/LeaveData
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> LeaveData(
        int? year,
        string? leaveType,
        string? status,
        int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản."
            });

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (employee == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hồ sơ nhân viên."
            });

        var selectedYear = year ?? DateTime.Today.Year;

        if (selectedYear < 2000 || selectedYear > 2100)
            return BadRequest(new
            {
                success = false,
                message = "Năm lọc không hợp lệ."
            });

        var yearStart = new DateOnly(selectedYear, 1, 1);
        var nextYear = yearStart.AddYears(1);

        var requests = await _context.LeaveRequests
            .AsNoTracking()
            .Where(x =>
                x.EmployeeId == employee.EmployeeId &&
                x.StartDate < nextYear &&
                x.EndDate >= yearStart)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        // Thống kê
        var pendingCount = requests.Count(x =>
            string.Equals(x.Status, "Pending",
                StringComparison.OrdinalIgnoreCase));

        var approvedCount = requests.Count(x =>
            string.Equals(x.Status, "Approved",
                StringComparison.OrdinalIgnoreCase));

        var rejectedCount = requests.Count(x =>
            string.Equals(x.Status, "Rejected",
                StringComparison.OrdinalIgnoreCase));

        // Số ngày nghỉ đã duyệt trong năm đang xem
        var approvedDays = requests
            .Where(x => string.Equals(
                x.Status, "Approved",
                StringComparison.OrdinalIgnoreCase))
            .Sum(x =>
            {
                var from = x.StartDate < yearStart
                    ? yearStart : x.StartDate;

                var to = x.EndDate >= nextYear
                    ? nextYear.AddDays(-1) : x.EndDate;

                return Math.Max(0, to.DayNumber - from.DayNumber + 1);
            });

        // Lọc loại nghỉ
        if (!string.IsNullOrWhiteSpace(leaveType))
        {
            requests = requests
                .Where(x => string.Equals(
                    x.LeaveType,
                    leaveType,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            requests = requests
                .Where(x => string.Equals(
                    x.Status,
                    status,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Phân trang
        const int pageSize = 10;

        page = Math.Max(1, page);

        var totalRecords = requests.Count;

        var totalPages = (int)Math.Ceiling(
            totalRecords / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var data = requests
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                id = x.LeaveRequestId,
                leaveType = x.LeaveType,
                startDate = x.StartDate.ToString("dd/MM/yyyy"),
                endDate = x.EndDate.ToString("dd/MM/yyyy"),
                totalDays =
                    x.EndDate.DayNumber - x.StartDate.DayNumber + 1,
                reason = x.Reason,
                status = x.Status.ToLowerInvariant(),
                statusText = x.Status.ToLowerInvariant() switch
                {
                    "pending" => "Chờ phê duyệt",
                    "approved" => "Đã phê duyệt",
                    "rejected" => "Đã từ chối",
                    "cancelled" => "Đã hủy",
                    _ => x.Status
                },
                createdAt = x.CreatedAt.ToLocalTime()
                    .ToString("dd/MM/yyyy HH:mm"),
                approvalNote = x.ApprovalNote,
                canCancel = string.Equals(
                    x.Status, "Pending",
                    StringComparison.OrdinalIgnoreCase)
            })
            .ToList();

        return Json(new
        {
            success = true,

            employee = new
            {
                employee.EmployeeId,
                employee.EmployeeCode,
                employee.FullName
            },

            statistics = new
            {
                totalRequests = requests.Count,
                pendingRequests = pendingCount,
                approvedRequests = approvedCount,
                rejectedRequests = rejectedCount,
                approvedDays
            },

            data,

            filters = new
            {
                leaveTypes = new[]
                {
                    "Annual Leave",
                    "Sick Leave",
                    "Personal Leave",
                    "Unpaid Leave"
                }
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


    // ==========================================
    // API: SUBMIT EMPLOYEE LEAVE REQUEST
    // POST /Employee/SubmitLeaveRequest
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitLeaveRequest(
        string leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string reason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản."
            });

        var employee = await _context.Employees
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (employee == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hồ sơ nhân viên."
            });
        var normalizedLeaveType = leaveType?.Trim();
        var allowedTypes = new[]
        {
            "Annual Leave",
            "Sick Leave",
            "Personal Leave",
            "Unpaid Leave"
        };

        if (!allowedTypes.Contains(
            normalizedLeaveType,
            StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                success = false,
                message = "Loại nghỉ phép không hợp lệ."
            });
        }

        if (startDate > endDate)
            return BadRequest(new
            {
                success = false,
                message = "Ngày bắt đầu không được sau ngày kết thúc."
            });

        if (string.IsNullOrWhiteSpace(reason))
            return BadRequest(new
            {
                success = false,
                message = "Vui lòng nhập lý do nghỉ phép."
            });

        if (reason.Trim().Length > 1000)
            return BadRequest(new
            {
                success = false,
                message = "Lý do nghỉ phép không được vượt quá 1000 ký tự."
            });

        // Không cho trùng khoảng thời gian với đơn đang chờ
        // hoặc đã được phê duyệt.
        var hasOverlap = await _context.LeaveRequests.AnyAsync(x =>
            x.EmployeeId == employee.EmployeeId &&
            x.StartDate <= endDate &&
            x.EndDate >= startDate &&
            (x.Status == "Pending" || x.Status == "Approved"));

        if (hasOverlap)
            return Conflict(new
            {
                success = false,
                message = "Khoảng thời gian này đã có đơn nghỉ phép đang chờ hoặc được duyệt."
            });

        var request =
            new MBA_QuyThaiHR.Domain.MBA_Entities.MBALeaveRequest
            {
                EmployeeId = employee.EmployeeId,
                LeaveType = allowedTypes.First(x =>
                    string.Equals(x, normalizedLeaveType,
                        StringComparison.OrdinalIgnoreCase)),
                StartDate = startDate,
                EndDate = endDate,
                Reason = reason.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

        _context.LeaveRequests.Add(request);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Gửi đơn nghỉ phép thành công.",
            requestId = request.LeaveRequestId
        });
    }


    // ==========================================
    // API: CANCEL EMPLOYEE LEAVE REQUEST
    // POST /Employee/CancelLeaveRequest
    // ==========================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelLeaveRequest(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản."
            });

        var employee = await _context.Employees
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (employee == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hồ sơ nhân viên."
            });

        var request = await _context.LeaveRequests
            .FirstOrDefaultAsync(x =>
                x.LeaveRequestId == id &&
                x.EmployeeId == employee.EmployeeId);

        if (request == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy đơn nghỉ phép."
            });

        if (!string.Equals(
            request.Status,
            "Pending",
            StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new
            {
                success = false,
                message = "Chỉ có thể hủy đơn đang chờ phê duyệt."
            });
        }

        request.Status = "Cancelled";

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Đã hủy đơn nghỉ phép."
        });
    }


    public IActionResult mba_Salary()
    {
        return View();
    }

    // ==========================================
    // API: EMPLOYEE SALARY DATA
    // GET /Employee/SalaryData
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> SalaryData(
        int? periodYear,
        int? month,
        int? year,
        string? paymentStatus,
         int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản đăng nhập."
            });

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (employee == null)
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy hồ sơ nhân viên."
            });

        var selectedYear = periodYear ?? DateTime.Today.Year;
        var selectedMonth = month ?? DateTime.Today.Month;

        if (selectedYear < 2000 || selectedYear > 2100 ||
            selectedMonth < 1 || selectedMonth > 12)
        {
            return BadRequest(new
            {
                success = false,
                message = "Kỳ lương không hợp lệ."
            });
        }

        // Chỉ lấy bảng lương đã duyệt và chốt.
        var payrollQuery = _context.PayrollDetails
            .AsNoTracking()
            .Where(d =>
                d.EmployeeId == employee.EmployeeId &&
                (d.Payroll.Status == "Approved" ||
                 d.Payroll.Status == "Paid") &&
                d.Payroll.FinalizedAt != null);

        // Lịch sử theo năm
        var allRows = await payrollQuery
            .OrderByDescending(d => d.Payroll.PayrollYear)
            .ThenByDescending(d => d.Payroll.PayrollMonth)
            .Select(d => new
            {
                d.PayrollDetailId,
                PayrollMonth = d.Payroll.PayrollMonth,
                PayrollYear = d.Payroll.PayrollYear,
                d.BaseSalary,
                d.Allowance,
                d.Bonus,
                d.OvertimePay,
                d.OtherIncome,
                d.SocialInsurance,
                d.HealthInsurance,
                d.UnemploymentInsurance,
                d.PersonalIncomeTax,
                d.OtherDeductions,
                d.Deduction,
                d.GrossSalary,
                d.NetSalary,
                d.TotalWorkDays,
                d.PaidLeaveDays,

                Payment = _context.PayrollPayments
                    .Where(p => p.PayrollDetailId == d.PayrollDetailId)
                    .Select(p => new
                    {
                        p.Status,
                        p.PaymentDate,
                        p.PaymentMethod,
                        p.TransactionReference
                    })
                    .FirstOrDefault()
            })
            .ToListAsync();

        // Kỳ lương đang xem
        var current = allRows.FirstOrDefault(x =>
            x.PayrollYear == selectedYear &&
            x.PayrollMonth == selectedMonth);

       
        if (year.HasValue)
        {
            allRows = allRows
                .Where(x => x.PayrollYear == year.Value)
                .ToList();
        }
        // Lọc lịch sử
        var filteredRows = allRows.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(paymentStatus))
        {
            filteredRows = filteredRows.Where(x =>
                string.Equals(
                    x.Payment?.Status ?? "Unpaid",
                    paymentStatus,
                    StringComparison.OrdinalIgnoreCase));
        }

        // Phân trang
        const int pageSize = 10;

        page = Math.Max(1, page);

        var totalRecords = filteredRows.Count();

        var totalPages = (int)Math.Ceiling(
            totalRecords / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var data = filteredRows
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                payrollDetailId = x.PayrollDetailId,
                payrollMonth = x.PayrollMonth,
                payrollYear = x.PayrollYear,

                baseSalary = x.BaseSalary,
                allowance = x.Allowance,
                bonus = x.Bonus,
                overtimePay = x.OvertimePay,
                otherIncome = x.OtherIncome,

                deduction = x.Deduction,
                grossSalary = x.GrossSalary,
                netSalary = x.NetSalary,

                paymentDate = x.Payment == null
                ? "—"
                : x.Payment.PaymentDate.ToString("dd/MM/yyyy"),

                paymentStatus = x.Payment?.Status ?? "Unpaid",

                paymentMethod = x.Payment?.PaymentMethod ?? "—",

                transactionReference =
                    x.Payment?.TransactionReference ?? "—"
            })
            .ToList();

        // Thống kê kỳ lương đang chọn
        var summary = current == null ? null : new
        {
            payrollMonth = current.PayrollMonth,
            payrollYear = current.PayrollYear,

            baseSalary = current.BaseSalary,
            allowance = current.Allowance,
            bonus = current.Bonus,
            overtimePay = current.OvertimePay,
            otherIncome = current.OtherIncome,

            socialInsurance = current.SocialInsurance,
            healthInsurance = current.HealthInsurance,
            unemploymentInsurance = current.UnemploymentInsurance,
            personalIncomeTax = current.PersonalIncomeTax,
            otherDeduction = current.OtherDeductions,

            deduction = current.Deduction,
            grossSalary = current.GrossSalary,
            netSalary = current.NetSalary,

            paymentStatus = current.Payment?.Status ?? "Unpaid",
            paymentDate = current.Payment == null
            ? "—"
            : current.Payment.PaymentDate.ToString("dd/MM/yyyy"),
            paymentMethod = current.Payment?.PaymentMethod ?? "—",
            transactionReference =
                current.Payment?.TransactionReference ?? "—"
        };

        return Json(new
        {
            success = true,
            summary,

            years = allRows
                .Select(x => x.PayrollYear)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList(),

            data,

            pagination = new
            {
                page,
                pageSize,
                totalRecords,
                totalPages
            }
        });
    }

    // ==========================================
    // API: EXPORT EMPLOYEE PAYROLL HISTORY
    // GET /Employee/ExportSalaryHistory
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> ExportSalaryHistory(
        int? year,
        string? paymentStatus)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized("Không xác định được tài khoản.");

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (employee == null)
            return NotFound("Không tìm thấy hồ sơ nhân viên.");

        var query = _context.PayrollDetails
            .AsNoTracking()
            .Where(d =>
                d.EmployeeId == employee.EmployeeId &&
                (d.Payroll.Status == "Approved" ||
                 d.Payroll.Status == "Paid") &&
                d.Payroll.FinalizedAt != null);

        if (year.HasValue)
            query = query.Where(d => d.Payroll.PayrollYear == year.Value);

        var rows = await query
            .OrderByDescending(d => d.Payroll.PayrollYear)
            .ThenByDescending(d => d.Payroll.PayrollMonth)
            .Select(d => new
            {
                PayrollMonth = d.Payroll.PayrollMonth,
                PayrollYear = d.Payroll.PayrollYear,
                d.BaseSalary,
                d.Allowance,
                d.Bonus,
                d.OvertimePay,
                d.OtherIncome,
                d.Deduction,
                d.GrossSalary,
                d.NetSalary,

                Payment = _context.PayrollPayments
                    .Where(p => p.PayrollDetailId == d.PayrollDetailId)
                    .Select(p => new
                    {
                        p.Status,
                        p.PaymentDate,
                        p.PaymentMethod,
                        p.TransactionReference
                    })
                    .FirstOrDefault()
            })
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(paymentStatus))
        {
            rows = rows.Where(x => string.Equals(
                x.Payment?.Status ?? "Unpaid",
                paymentStatus,
                StringComparison.OrdinalIgnoreCase)).ToList();
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Payroll History");

        string[] headers =
        {
            "Payroll Period",
            "Base Salary",
            "Allowances",
            "Bonus",
            "Overtime",
            "Other Income",
            "Gross Salary",
            "Deductions",
            "Net Salary",
            "Payment Date",
            "Payment Method",
            "Payment Status",
            "Transaction Reference"
        };

        for (int i = 0; i < headers.Length; i++)
            worksheet.Cell(1, i + 1).Value = headers[i];

        worksheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;

        int row = 2;

        foreach (var item in rows)
        {
            worksheet.Cell(row, 1).Value =
                $"{item.PayrollMonth:D2}/{item.PayrollYear}";

            worksheet.Cell(row, 2).Value = item.BaseSalary;
            worksheet.Cell(row, 3).Value = item.Allowance;
            worksheet.Cell(row, 4).Value = item.Bonus;
            worksheet.Cell(row, 5).Value = item.OvertimePay;
            worksheet.Cell(row, 6).Value = item.OtherIncome;
            worksheet.Cell(row, 7).Value = item.GrossSalary;
            worksheet.Cell(row, 8).Value = item.Deduction;
            worksheet.Cell(row, 9).Value = item.NetSalary;

            worksheet.Cell(row, 10).Value =
                item.Payment == null
                ? "—"
                : item.Payment.PaymentDate.ToString("dd/MM/yyyy");

            worksheet.Cell(row, 11).Value =
                item.Payment?.PaymentMethod ?? "—";

            worksheet.Cell(row, 12).Value =
                item.Payment?.Status ?? "Unpaid";

            worksheet.Cell(row, 13).Value =
                item.Payment?.TransactionReference ?? "—";

            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Payroll_{employee.EmployeeCode}_{year ?? DateTime.Today.Year}.xlsx");
    }

    // ==========================================
    // API: EMPLOYEE DASHBOARD
    // GET /Employee/DashboardData
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> DashboardData()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản đăng nhập."
            });
        }

        // Tìm hồ sơ nhân viên theo tài khoản Identity
        var employee = await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Tài khoản chưa được liên kết với hồ sơ nhân viên."
            });
        }

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var firstDayOfMonth =
            new DateTime(today.Year, today.Month, 1);

        var firstDayOfNextMonth =
            firstDayOfMonth.AddMonths(1);

        var firstDayOfYear =
            new DateOnly(today.Year, 1, 1);

        var firstDayOfNextYear =
            firstDayOfYear.AddYears(1);

        // ======================================
        // 1. CHẤM CÔNG TRONG THÁNG
        // ======================================

        var monthlyAttendanceQuery = _context.AttendanceRecords
            .AsNoTracking()
            .Where(a =>
                a.EmployeeId == employee.EmployeeId &&
                a.CheckInTime >= firstDayOfMonth &&
                a.CheckInTime < firstDayOfNextMonth);

        var attendanceCount =
            await monthlyAttendanceQuery.CountAsync();

        var workingDays = await monthlyAttendanceQuery
            .Select(a => a.CheckInTime.Date)
            .Distinct()
            .CountAsync();

        // ======================================
        // 2. ĐƠN NGHỈ PHÉP ĐANG CHỜ
        // ======================================

        var pendingRequests = await _context.LeaveRequests
            .AsNoTracking()
            .CountAsync(l =>
                l.EmployeeId == employee.EmployeeId &&
                l.Status == "Pending");

        // ======================================
        // 3. ĐƠN NGHỈ PHÉP ĐÃ ĐƯỢC DUYỆT
        // TRONG NĂM HIỆN TẠI
        // ======================================

        var approvedLeaveRequests = await _context.LeaveRequests
            .AsNoTracking()
            .CountAsync(l =>
                l.EmployeeId == employee.EmployeeId &&
                l.ApprovedAt != null &&
                l.StartDate < firstDayOfNextYear &&
                l.EndDate >= firstDayOfYear);

        // ======================================
        // 4. CHẤM CÔNG HÔM NAY
        // ======================================

        var todayAttendance = await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a =>
                a.EmployeeId == employee.EmployeeId &&
                a.CheckInTime >= today &&
                a.CheckInTime < tomorrow)
            .OrderByDescending(a => a.CheckInTime)
            .FirstOrDefaultAsync();

        string checkInText = "—";
        string checkOutText = "—";
        string workingHoursText = "—";

        if (todayAttendance != null)
        {
            checkInText =
                todayAttendance.CheckInTime.ToString("HH:mm");

            if (todayAttendance.CheckOutTime.HasValue)
            {
                var checkOut =
                    todayAttendance.CheckOutTime.Value;

                checkOutText = checkOut.ToString("HH:mm");

                var duration =
                    checkOut - todayAttendance.CheckInTime;

                workingHoursText =
                    $"{Math.Max(0, duration.TotalHours):0.0} giờ";
            }
            else
            {
                checkOutText = "Chưa checkout";

                var duration =
                    DateTime.Now - todayAttendance.CheckInTime;

                workingHoursText =
                    $"{Math.Max(0, duration.TotalHours):0.0} giờ";
            }
        }

        // ======================================
        // 5. TRẢ DỮ LIỆU DASHBOARD
        // ======================================

        return Json(new
        {
            success = true,

            employee = new
            {
                employeeId = employee.EmployeeId,
                employeeCode = employee.EmployeeCode,
                fullName = employee.FullName,

                departmentName =
                    employee.Department?.DepartmentName
                    ?? "Chưa phân công",

                positionName =
                    employee.Position?.PositionName
                    ?? "Chưa cập nhật"
            },

            statistics = new
            {
                attendanceCount,
                workingDays,
                pendingRequests,
                approvedLeaveRequests
            },

            todayAttendance = new
            {
                checkIn = checkInText,
                checkOut = checkOutText,
                workingHours = workingHoursText,

                hasAttendance = todayAttendance != null,

                isCheckedOut =
                    todayAttendance?.CheckOutTime != null
            }
        });
    }
    // ==========================================
    // API: EMPLOYEE ATTENDANCE DATA
    // GET /Employee/AttendanceData
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> AttendanceData(
        string? month,
        string? dateFrom,
        string? dateTo,
        string? status,
        int page = 1)
    {
        // 1. Xác định nhân viên đang đăng nhập
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Không xác định được tài khoản đăng nhập."
            });
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Tài khoản chưa được liên kết với hồ sơ nhân viên."
            });
        }

        // 2. Xác định tháng cần xem
        if (!DateTime.TryParseExact(
            month,
            "yyyy-MM",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out var selectedMonth))
        {
            selectedMonth = DateTime.Today;
        }

        var startDate = new DateOnly(
            selectedMonth.Year,
            selectedMonth.Month,
            1);

        var endDate = startDate.AddMonths(1);
        var now = DateTime.Now;
        // Kiểm tra ngày lọc trước khi truy vấn dữ liệu
        DateOnly? fromDate = null;
        DateOnly? toDate = null;

        if (!string.IsNullOrWhiteSpace(dateFrom))
        {
            if (!DateOnly.TryParseExact(
                dateFrom,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var parsedFrom))
            {
                return BadRequest("Ngày bắt đầu không hợp lệ.");
            }

            fromDate = parsedFrom;
        }

        if (!string.IsNullOrWhiteSpace(dateTo))
        {
            if (!DateOnly.TryParseExact(
                dateTo,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var parsedTo))
            {
                return BadRequest("Ngày kết thúc không hợp lệ.");
            }

            toDate = parsedTo;
        }

        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value > toDate.Value)
        {
            return BadRequest("Ngày bắt đầu không được sau ngày kết thúc.");
        }
        // 3. Lấy lịch làm việc của nhân viên
        var schedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Shift)
            .Where(s =>
                s.EmployeeId == employee.EmployeeId &&
                s.IsActive &&
                s.Shift.IsActive &&
                s.WorkDate >= startDate &&
                s.WorkDate < endDate)
            .ToListAsync();

        // 4. Tạo mã phiên theo đúng quy tắc của HR
        var sessionCodes = schedules
            .Select(s =>
                $"ATT-{s.WorkDate:yyyyMMdd}-{s.ShiftId}")
            .Distinct()
            .ToList();

        var sessions = await _context.QrAttendanceSessions
            .AsNoTracking()
            .Where(s => sessionCodes.Contains(s.SessionCode))
            .ToDictionaryAsync(s => s.SessionCode);

        // 5. Lấy bản ghi chấm công của nhân viên
        var sessionIds = sessions.Values
            .Select(s => s.QrAttendanceSessionId)
            .ToList();

        var attendanceRecords = await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a =>
                a.EmployeeId == employee.EmployeeId &&
                sessionIds.Contains(a.QrAttendanceSessionId))
            .ToListAsync();

        var attendanceLookup = attendanceRecords
              .ToDictionary(
               a => $"{a.EmployeeId}_{a.QrAttendanceSessionId}");

        // 6. Lấy ngày nghỉ lễ
        var holidays = await _context.Holidays
            .AsNoTracking()
            .Where(h =>
                h.IsActive &&
                h.HolidayDate >= startDate &&
                h.HolidayDate < endDate)
            .Select(h => h.HolidayDate)
            .ToListAsync();

        var holidaySet = holidays.ToHashSet();

        // 7. Lấy đơn nghỉ phép đã duyệt
        var approvedLeaves = await _context.LeaveRequests
            .AsNoTracking()
            .Where(l =>
                l.EmployeeId == employee.EmployeeId &&
                l.ApprovedAt != null &&
                l.StartDate < endDate &&
                l.EndDate >= startDate)
            .Select(l => new
            {
                l.StartDate,
                l.EndDate
            })
            .ToListAsync();

        // 8. Tạo dữ liệu từng ca bằng tuple
        // Không tạo Model / DTO / ViewModel mới

        var rows = new List<(
            DateOnly WorkDate,
            string ShiftName,
            DateTime ShiftStart,
            DateTime? CheckInTime,
            DateTime? CheckOutTime,
            double? TotalHours,
            int LateMinutes,
            int EarlyLeaveMinutes,
            string Status,
            string StatusText,
            string Note
        )>();

        foreach (var schedule in schedules)
        {
            var sessionCode =
                $"ATT-{schedule.WorkDate:yyyyMMdd}-{schedule.ShiftId}";

            sessions.TryGetValue(sessionCode, out var session);

            MBA_QuyThaiHR.Domain.MBA_Entities.MBAAttendanceRecord? record = null;

            if (session != null)
            {
                attendanceLookup.TryGetValue(
               $"{employee.EmployeeId}_{session.QrAttendanceSessionId}",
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
            string note = record?.Notes ?? "";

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

                if (record.EarlyLeaveMinutes > 0)
                {
                    var earlyNote =
                        $"Về sớm {record.EarlyLeaveMinutes} phút";

                    note = string.IsNullOrWhiteSpace(note)
                        ? earlyNote
                        : $"{note} | {earlyNote}";
                }
            }
            else
            {
                var isApprovedLeave = approvedLeaves.Any(l =>
                    l.StartDate <= schedule.WorkDate &&
                    l.EndDate >= schedule.WorkDate);

                var isHoliday =
                    holidaySet.Contains(schedule.WorkDate);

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

            rows.Add((
                schedule.WorkDate,
                schedule.Shift.ShiftName,
                shiftStart,
                record?.CheckInTime,
                record?.CheckOutTime,
                totalHours,
                record?.LateMinutes ?? 0,
                record?.EarlyLeaveMinutes ?? 0,
                rowStatus,
                statusText,
                note
            ));
        }

        // 9. Sắp xếp lịch sử
        rows = rows
            .OrderByDescending(x => x.WorkDate)
            .ThenBy(x => x.ShiftStart)
            .ToList();

        // 10. Thống kê trong tháng
        var presentDays = rows
            .Where(x => x.CheckInTime.HasValue)
            .Select(x => x.WorkDate)
            .Distinct()
            .Count();

        var lateArrivals = rows.Count(x => x.LateMinutes > 0);

        var earlyDepartures =
            rows.Count(x => x.EarlyLeaveMinutes > 0);

        var totalWorkingHours = rows
            .Where(x => x.TotalHours.HasValue)
            .Sum(x => x.TotalHours ?? 0);

        // 11. Thông tin chấm công hôm nay
        var todayRow = rows
            .Where(x =>
                x.WorkDate == DateOnly.FromDateTime(DateTime.Today))
            .OrderBy(x => x.ShiftStart)
            .FirstOrDefault();

        

     

        var filteredRows = rows.AsEnumerable();

        if (fromDate.HasValue)
        {
            filteredRows = filteredRows.Where(
                x => x.WorkDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            filteredRows = filteredRows.Where(
                x => x.WorkDate <= toDate.Value);
        }

        // 13. Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            filteredRows = filteredRows.Where(x =>
                string.Equals(
                    x.Status,
                    status,
                    StringComparison.OrdinalIgnoreCase));
        }

        var result = filteredRows.ToList();

        // 14. Phân trang
        const int pageSize = 10;

        page = Math.Max(1, page);

        var totalRecords = result.Count;

        var totalPages = (int)Math.Ceiling(
            totalRecords / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var data = result
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                workDate = x.WorkDate.ToString("dd/MM/yyyy"),
                shiftName = x.ShiftName,
                checkIn = x.CheckInTime?.ToString("HH:mm") ?? "--",
                checkOut = x.CheckOutTime?.ToString("HH:mm") ?? "--",
                totalHours = x.TotalHours.HasValue
                    ? x.TotalHours.Value.ToString("0.##")
                    : "--",
                status = x.Status,
                statusText = x.StatusText,
                note = x.Note
            })
            .ToList();

        return Json(new
        {
            success = true,

            statistics = new
            {
                presentDays,
                lateArrivals,
                earlyDepartures,
                totalWorkingHours = totalWorkingHours.ToString("0.##")
            },

            todayAttendance = todayRow.WorkDate == default
                ? null
                : new
                {
                    status = todayRow.Status,
                    statusText = todayRow.StatusText,
                    checkIn = todayRow.CheckInTime?.ToString("HH:mm") ?? "--",
                    checkOut = todayRow.CheckOutTime?.ToString("HH:mm") ?? "--",
                    workingHours = todayRow.TotalHours.HasValue
                        ? todayRow.TotalHours.Value.ToString("0.##")
                        : "--"
                },

            data,

            pagination = new
            {
                page,
                pageSize,
                totalRecords,
                totalPages
            }
        });
    }
    // ==========================================
    // API: EXPORT EMPLOYEE ATTENDANCE
    // GET /Employee/ExportAttendance
    // ==========================================


    // ==========================================
    // API: EXPORT EMPLOYEE ATTENDANCE EXCEL
    // GET /Employee/ExportAttendance
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> ExportAttendance(
        string? month,
        string? dateFrom,
        string? dateTo,
        string? status)
    {
        // 1. Xác định nhân viên đang đăng nhập
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized("Không xác định được tài khoản.");

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId);

        if (employee == null)
            return NotFound("Không tìm thấy hồ sơ nhân viên.");

        // 2. Xác định tháng
        if (!DateTime.TryParseExact(
            month,
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var selectedMonth))
        {
            selectedMonth = DateTime.Today;
        }

        var startDate = new DateOnly(
            selectedMonth.Year,
            selectedMonth.Month,
            1);

        var endDate = startDate.AddMonths(1);
        var now = DateTime.Now;

        // 3. Kiểm tra bộ lọc ngày
        DateOnly? fromDate = null;
        DateOnly? toDate = null;

        if (!string.IsNullOrWhiteSpace(dateFrom))
        {
            if (!DateOnly.TryParseExact(
                dateFrom,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedFrom))
            {
                return BadRequest("Ngày bắt đầu không hợp lệ.");
            }

            fromDate = parsedFrom;
        }

        if (!string.IsNullOrWhiteSpace(dateTo))
        {
            if (!DateOnly.TryParseExact(
                dateTo,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedTo))
            {
                return BadRequest("Ngày kết thúc không hợp lệ.");
            }

            toDate = parsedTo;
        }

        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value > toDate.Value)
        {
            return BadRequest(
                "Ngày bắt đầu không được sau ngày kết thúc.");
        }

        // 4. Lấy lịch làm việc
        var schedules = await _context.Schedules
            .AsNoTracking()
            .Include(s => s.Shift)
            .Where(s =>
                s.EmployeeId == employee.EmployeeId &&
                s.IsActive &&
                s.Shift.IsActive &&
                s.WorkDate >= startDate &&
                s.WorkDate < endDate)
            .ToListAsync();

        // 5. Lấy phiên QR
        var sessionCodes = schedules
            .Select(s =>
                $"ATT-{s.WorkDate:yyyyMMdd}-{s.ShiftId}")
            .Distinct()
            .ToList();

        var sessions = await _context.QrAttendanceSessions
            .AsNoTracking()
            .Where(s => sessionCodes.Contains(s.SessionCode))
            .ToDictionaryAsync(s => s.SessionCode);

        var sessionIds = sessions.Values
            .Select(s => s.QrAttendanceSessionId)
            .ToList();

        // 6. Lấy bản ghi chấm công
        var attendanceRecords = await _context.AttendanceRecords
            .AsNoTracking()
            .Where(a =>
                a.EmployeeId == employee.EmployeeId &&
                sessionIds.Contains(a.QrAttendanceSessionId))
            .ToListAsync();

        var attendanceLookup = attendanceRecords
            .ToDictionary(
                a => $"{a.EmployeeId}_{a.QrAttendanceSessionId}");

        // 7. Ngày nghỉ lễ
        var holidays = await _context.Holidays
            .AsNoTracking()
            .Where(h =>
                h.IsActive &&
                h.HolidayDate >= startDate &&
                h.HolidayDate < endDate)
            .Select(h => h.HolidayDate)
            .ToListAsync();

        var holidaySet = holidays.ToHashSet();

        // 8. Đơn nghỉ phép đã duyệt
        var approvedLeaves = await _context.LeaveRequests
            .AsNoTracking()
            .Where(l =>
                l.EmployeeId == employee.EmployeeId &&
                l.ApprovedAt != null &&
                l.StartDate < endDate &&
                l.EndDate >= startDate)
            .Select(l => new
            {
                l.StartDate,
                l.EndDate
            })
            .ToListAsync();

        // 9. Tạo dữ liệu theo đúng cấu trúc AttendanceData
        var rows = new List<(
            DateOnly WorkDate,
            string ShiftName,
            DateTime ShiftStart,
            DateTime? CheckInTime,
            DateTime? CheckOutTime,
            double? TotalHours,
            int LateMinutes,
            int EarlyLeaveMinutes,
            string Status,
            string StatusText,
            string Note
        )>();

        foreach (var schedule in schedules)
        {
            var sessionCode =
                $"ATT-{schedule.WorkDate:yyyyMMdd}-{schedule.ShiftId}";

            sessions.TryGetValue(sessionCode, out var session);

            MBA_QuyThaiHR.Domain.MBA_Entities.MBAAttendanceRecord? record = null;

            if (session != null)
            {
                attendanceLookup.TryGetValue(
                    $"{employee.EmployeeId}_{session.QrAttendanceSessionId}",
                    out record);
            }

            var shiftStart = schedule.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(schedule.Shift.StartTime));

            var shiftEnd = schedule.WorkDate.ToDateTime(
                TimeOnly.FromTimeSpan(schedule.Shift.EndTime));

            if (schedule.Shift.IsOvernight)
                shiftEnd = shiftEnd.AddDays(1);

            string rowStatus;
            string statusText;
            string note = record?.Notes ?? "";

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
                    statusText = "Chưa checkout";

                if (record.EarlyLeaveMinutes > 0)
                {
                    var earlyNote =
                        $"Về sớm {record.EarlyLeaveMinutes} phút";

                    note = string.IsNullOrWhiteSpace(note)
                        ? earlyNote
                        : $"{note} | {earlyNote}";
                }
            }
            else
            {
                var isApprovedLeave = approvedLeaves.Any(l =>
                    l.StartDate <= schedule.WorkDate &&
                    l.EndDate >= schedule.WorkDate);

                var isHoliday = holidaySet.Contains(schedule.WorkDate);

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

            rows.Add((
                schedule.WorkDate,
                schedule.Shift.ShiftName,
                shiftStart,
                record?.CheckInTime,
                record?.CheckOutTime,
                totalHours,
                record?.LateMinutes ?? 0,
                record?.EarlyLeaveMinutes ?? 0,
                rowStatus,
                statusText,
                note
            ));
        }

        // 10. Lọc ngày
        var filteredRows = rows.AsEnumerable();

        if (fromDate.HasValue)
            filteredRows = filteredRows.Where(
                x => x.WorkDate >= fromDate.Value);

        if (toDate.HasValue)
            filteredRows = filteredRows.Where(
                x => x.WorkDate <= toDate.Value);

        // 11. Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            filteredRows = filteredRows.Where(x =>
                string.Equals(
                    x.Status,
                    status,
                    StringComparison.OrdinalIgnoreCase));
        }

        var orderedRows = filteredRows
            .OrderByDescending(x => x.WorkDate)
            .ThenBy(x => x.ShiftStart)
            .ToList();

        // 12. Tạo Excel
        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Attendance");

        worksheet.Range("A1:G1").Merge();
        worksheet.Cell("A1").Value =
            "EMPLOYEE ATTENDANCE REPORT";

        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;
        worksheet.Cell("A1").Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        worksheet.Cell("A2").Value = "Employee code:";
        worksheet.Cell("B2").Value = employee.EmployeeCode;

        worksheet.Cell("D2").Value = "Employee name:";
        worksheet.Cell("E2").Value = employee.FullName;

        worksheet.Cell("A3").Value = "Report month:";
        worksheet.Cell("B3").Value =
            selectedMonth.ToString("MM/yyyy");

        string[] headers =
        {
            "Date",
            "Shift",
            "Check-in",
            "Check-out",
            "Working hours",
            "Status",
            "Note"
        };

        const int headerRow = 5;

        for (int i = 0; i < headers.Length; i++)
            worksheet.Cell(headerRow, i + 1).Value = headers[i];

        var headerRange = worksheet.Range(
            headerRow, 1, headerRow, headers.Length);

        headerRange.Style.Font.Bold = true;
        headerRange.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        headerRange.Style.Border.BottomBorder =
            XLBorderStyleValues.Thin;

        // 13. Ghi dữ liệu
        var currentRow = headerRow + 1;

        foreach (var item in orderedRows)
        {
            worksheet.Cell(currentRow, 1).Value =
                item.WorkDate.ToDateTime(TimeOnly.MinValue);

            worksheet.Cell(currentRow, 1).Style.DateFormat.Format =
                "dd/mm/yyyy";

            worksheet.Cell(currentRow, 2).Value = item.ShiftName;

            worksheet.Cell(currentRow, 3).Value =
                item.CheckInTime.HasValue
                    ? item.CheckInTime.Value.ToString("HH:mm")
                    : "--";

            worksheet.Cell(currentRow, 4).Value =
                item.CheckOutTime.HasValue
                    ? item.CheckOutTime.Value.ToString("HH:mm")
                    : "--";

            if (item.TotalHours.HasValue)
            {
                worksheet.Cell(currentRow, 5).Value =
                    item.TotalHours.Value;

                worksheet.Cell(currentRow, 5).Style.NumberFormat.Format =
                    "0.00";
            }
            else
            {
                worksheet.Cell(currentRow, 5).Value = "--";
            }

            worksheet.Cell(currentRow, 6).Value = item.StatusText;
            worksheet.Cell(currentRow, 7).Value = item.Note;

            currentRow++;
        }

        // 14. Định dạng bảng
        var lastRow = Math.Max(headerRow, currentRow - 1);

        var tableRange = worksheet.Range(
            headerRow, 1, lastRow, 7);

        tableRange.Style.Alignment.Vertical =
            XLAlignmentVerticalValues.Center;

        tableRange.Style.Border.BottomBorder =
            XLBorderStyleValues.Hair;

        if (orderedRows.Count > 0)
            tableRange.SetAutoFilter();

        worksheet.SheetView.FreezeRows(headerRow);
        worksheet.Columns().AdjustToContents();

        worksheet.Column(2).Width = 20;
        worksheet.Column(7).Width = 30;

        worksheet.Row(1).Height = 28;
        worksheet.Row(headerRow).Height = 24;

        // 15. Trả file Excel
        using var stream = new MemoryStream();

        workbook.SaveAs(stream);

        var fileName =
            $"Attendance_{employee.EmployeeCode}_{selectedMonth:yyyyMM}.xlsx";

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

}
