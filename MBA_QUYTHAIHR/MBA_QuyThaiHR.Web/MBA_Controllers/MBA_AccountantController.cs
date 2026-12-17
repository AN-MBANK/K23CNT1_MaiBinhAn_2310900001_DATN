using MBA_QuyThaiHR.Application.MBA_Payroll;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Payroll;
using MBA_QuyThaiHR.Application.MBA_Payments;
using MBA_QuyThaiHR.Web.MBA_Models.MBA_Payments;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace MBA_QuyThaiHR.Web.MBA_Controllers;

[Authorize(Roles = "Accountant")]
public class MBA_AccountantController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IMBA_PayrollService _payrollService;
    private readonly IMBA_PaymentService _paymentService;
    public MBA_AccountantController(
      ApplicationDbContext context,
      IMBA_PayrollService payrollService,
      IMBA_PaymentService paymentService)
    {
        _context = context;
        _payrollService = payrollService;
        _paymentService = paymentService;
    }
    public IActionResult mba_Index()
    {
        return View();
    }

    // =====================================
    // API: DỮ LIỆU DASHBOARD KẾ TOÁN
    // GET /Accountant/DashboardData
    // =====================================
    [HttpGet]
    public async Task<IActionResult> DashboardData()
    {
       
        // Các khoản lương đã được duyệt và chốt
        var eligibleDetails = await _context.PayrollDetails
            .AsNoTracking()
            .Where(d =>
                (d.Payroll.Status == "Approved" ||
                 d.Payroll.Status == "Paid") &&
                d.Payroll.FinalizedAt != null)
            .Select(d => new
            {
                d.NetSalary,
                d.GrossSalary,

                Payment = _context.PayrollPayments
                    .Where(p => p.PayrollDetailId == d.PayrollDetailId)
                    .Select(p => new
                    {
                        p.Amount,
                        p.Status
                    })
                    .FirstOrDefault()
            })
            .ToListAsync();

        // Giao dịch thanh toán thực tế
        var payments = await _context.PayrollPayments
            .AsNoTracking()
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new
            {
                p.PayrollPaymentId,
                p.Amount,
                p.Status,
                p.PaymentDate,
                p.PaymentMethod,
                EmployeeName = p.PayrollDetail.Employee.FullName,
                EmployeeCode = p.PayrollDetail.Employee.EmployeeCode,
                PayrollMonth = p.PayrollDetail.Payroll.PayrollMonth,
                PayrollYear = p.PayrollDetail.Payroll.PayrollYear
            })
            .ToListAsync();
        var pendingTransactionAmount = payments
            .Where(p => p.Status == "Pending" || p.Status == "Processing")
            .Sum(p => p.Amount);
        // Thống kê bảng lương
        var payrolls = await _context.Payrolls
            .AsNoTracking()
            .OrderByDescending(p => p.PayrollYear)
            .ThenByDescending(p => p.PayrollMonth)
            .Select(p => new
            {
                p.PayrollId,
                p.PayrollMonth,
                p.PayrollYear,
                p.Status,
                EmployeeCount = p.PayrollDetails.Count(),
                TotalAmount = p.PayrollDetails.Sum(d =>
                    (decimal?)d.GrossSalary) ?? 0
            })
            .ToListAsync();

        var totalGrossSalary = eligibleDetails.Sum(d => d.GrossSalary);

        var paidAmount = payments
            .Where(p => p.Status == "Paid")
            .Sum(p => p.Amount);

        // Số tiền lương còn chưa được thanh toán
        var pendingAmount = eligibleDetails.Sum(d =>
            d.NetSalary -
            (d.Payment?.Status == "Paid"
                ? d.Payment.Amount
                : 0));

        var payrollStatistics = new
        {
            total = payrolls.Count,

            unprocessed = payrolls.Count(p =>
                p.Status == "Draft"),

            processing = payrolls.Count(p =>
                p.Status != "Draft" &&
                p.Status != "Approved" &&
                p.Status != "Paid"),

            completed = payrolls.Count(p =>
                (p.Status == "Approved" ||
                 p.Status == "Paid"))
        };

        return Json(new
        {
            success = true,

            statistics = new
            {
                totalGrossSalary,
                paidAmount,
                pendingAmount,
                pendingTransactionAmount,
                payrollCount = payrolls.Count,

                paidTransactionCount = payments.Count(p =>
                    p.Status == "Paid"),

                pendingTransactionCount = payments.Count(p =>
                    p.Status == "Pending" ||
                    p.Status == "Processing"),

                totalTransactionCount = payments.Count
            },

            

            payrollStatistics,
          
            recentPayrolls = payrolls
                .Take(5)
                .ToList(),

            recentPayments = payments
                .Take(5)
                .ToList()
        });
    }

    public IActionResult mba_Payroll()
    {
        return View();
    }

    public IActionResult mba_Payments()
    {
        return View();
    }

    public IActionResult mba_Reports()
    {
        return View();
    }

    // =========================
    // API: DANH SÁCH PHÒNG BAN CHO REPORTS
    // GET /Accountant/ReportDepartmentsData
    // =========================
    [HttpGet]
    public async Task<IActionResult> ReportDepartmentsData()
    {
        var departments = await _context.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .Select(d => new
            {
                departmentId = d.DepartmentId,
                departmentName = d.DepartmentName
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = departments
        });
    }

    // =========================
    // API: DỮ LIỆU BÁO CÁO LƯƠNG
    // GET /Accountant/ReportsData
    // =========================
    [HttpGet]
    public async Task<IActionResult> ReportsData(
        int? year,
        int? departmentId)
    {
        var query = _context.PayrollDetails
            .AsNoTracking()
            .Where(d =>
                (d.Payroll.Status == "Approved" ||
                 d.Payroll.Status == "Paid") &&
                d.Payroll.FinalizedAt != null);

        // Lọc năm
        if (year.HasValue)
        {
            query = query.Where(d =>
                d.Payroll.PayrollYear == year.Value);
        }

        // Lọc phòng ban
        if (departmentId.HasValue)
        {
            query = query.Where(d =>
                d.Employee.DepartmentId == departmentId.Value);
        }

        // Tổng hợp thống kê
        var statistics = await query
            .GroupBy(d => 1)
            .Select(g => new
            {
                totalGrossSalary = g.Sum(x => x.GrossSalary),
                totalNetSalary = g.Sum(x => x.NetSalary),
                totalDeduction = g.Sum(x => x.Deduction),
                totalAllowance = g.Sum(x =>
                    x.Allowance + x.Bonus)
            })
            .FirstOrDefaultAsync();

        // Biến động quỹ lương theo tháng
        var monthlyData = await query
            .GroupBy(d => new
            {
                d.Payroll.PayrollYear,
                d.Payroll.PayrollMonth
            })
            .Select(g => new
            {
                year = g.Key.PayrollYear,
                month = g.Key.PayrollMonth,
                totalGrossSalary = g.Sum(x => x.GrossSalary),
                totalNetSalary = g.Sum(x => x.NetSalary)
            })
            .OrderBy(x => x.year)
            .ThenBy(x => x.month)
            .ToListAsync();

        // Báo cáo theo phòng ban
        var departmentData = await query
            .GroupBy(d => new
            {
                d.Employee.DepartmentId,
                departmentName = d.Employee.Department != null
                    ? d.Employee.Department.DepartmentName
                    : "Chưa phân phòng ban"
            })
            .Select(g => new
            {
                departmentId = g.Key.DepartmentId,
                departmentName = g.Key.departmentName,

                employeeCount = g.Select(x => x.EmployeeId)
                    .Distinct()
                    .Count(),

                baseSalary = g.Sum(x => x.BaseSalary),

                allowanceAndBonus = g.Sum(x =>
                    x.Allowance + x.Bonus),

                deduction = g.Sum(x => x.Deduction),

                netSalary = g.Sum(x => x.NetSalary)
            })
            .OrderBy(x => x.departmentName)
            .ToListAsync();

        return Json(new
        {
            success = true,

            statistics = new
            {
                totalGrossSalary =
                    statistics?.totalGrossSalary ?? 0,

                totalNetSalary =
                    statistics?.totalNetSalary ?? 0,

                totalDeduction =
                    statistics?.totalDeduction ?? 0,

                totalAllowance =
                    statistics?.totalAllowance ?? 0
            },

            monthlyData,
            departmentData
        });
    }

    // =====================================
    // API: XUẤT BÁO CÁO LƯƠNG EXCEL
    // GET /Accountant/ExportReports
    // =====================================
    [HttpGet]
    public async Task<IActionResult> ExportReports(
        int? year,
        int? departmentId)
    {
        var query = _context.PayrollDetails
            .AsNoTracking()
            .Include(d => d.Employee)
                .ThenInclude(e => e.Department)
            .Include(d => d.Payroll)
            .Where(d =>
                (d.Payroll.Status == "Approved" ||
                 d.Payroll.Status == "Paid") &&
                d.Payroll.FinalizedAt != null);

        // Lọc năm
        if (year.HasValue)
        {
            query = query.Where(d =>
                d.Payroll.PayrollYear == year.Value);
        }

        // Lọc phòng ban
        if (departmentId.HasValue)
        {
            query = query.Where(d =>
                d.Employee.DepartmentId == departmentId.Value);
        }

        var details = await query
            .OrderBy(d => d.Payroll.PayrollYear)
            .ThenBy(d => d.Payroll.PayrollMonth)
            .ThenBy(d => d.Employee.Department != null
            ? d.Employee.Department.DepartmentName
            : "Chưa phân phòng ban").ThenBy(d => d.Employee.EmployeeCode)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        // =====================================
        // SHEET 1: TỔNG QUAN
        // =====================================
        var summarySheet = workbook.Worksheets.Add("Tổng quan");

        summarySheet.Cell("A1").Value = "BÁO CÁO TIỀN LƯƠNG";
        summarySheet.Range("A1:B1").Merge();
        summarySheet.Cell("A1").Style.Font.Bold = true;
        summarySheet.Cell("A1").Style.Font.FontSize = 16;

        summarySheet.Cell("A3").Value = "Chỉ tiêu";
        summarySheet.Cell("B3").Value = "Giá trị";

        var gross = details.Sum(d => d.GrossSalary);
        var net = details.Sum(d => d.NetSalary);
        var deduction = details.Sum(d => d.Deduction);
        var allowance = details.Sum(d => d.Allowance + d.Bonus);

        summarySheet.Cell("A4").Value = "Tổng quỹ lương";
        summarySheet.Cell("B4").Value = gross;

        summarySheet.Cell("A5").Value = "Lương thực nhận";
        summarySheet.Cell("B5").Value = net;

        summarySheet.Cell("A6").Value = "Khoản khấu trừ";
        summarySheet.Cell("B6").Value = deduction;

        summarySheet.Cell("A7").Value = "Phụ cấp và thưởng";
        summarySheet.Cell("B7").Value = allowance;

        // Bộ lọc được áp dụng
        summarySheet.Cell("A9").Value = "Năm báo cáo";
        summarySheet.Cell("B9").Value = year?.ToString() ?? "Tất cả";

        summarySheet.Cell("A10").Value = "Phòng ban";
        summarySheet.Cell("B10").Value =
            departmentId?.ToString() ?? "Tất cả phòng ban";

        // =====================================
        // SHEET 2: THEO PHÒNG BAN
        // =====================================
        var departmentSheet =
            workbook.Worksheets.Add("Theo phòng ban");

        string[] departmentHeaders =
        {
            "Phòng ban",
            "Số nhân viên",
            "Lương cơ bản",
            "Phụ cấp & thưởng",
            "Khấu trừ",
            "Tổng thực nhận"
        };

        for (int i = 0; i < departmentHeaders.Length; i++)
        {
            departmentSheet.Cell(1, i + 1).Value =
                departmentHeaders[i];
        }

        var departments = details
            .GroupBy(d => new
            {
                d.Employee.DepartmentId,
                DepartmentName = d.Employee.Department != null
                    ? d.Employee.Department.DepartmentName
                    : "Chưa phân phòng ban"
            })
            .OrderBy(g => g.Key.DepartmentName);

        int departmentRow = 2;

        foreach (var group in departments)
        {
            departmentSheet.Cell(departmentRow, 1).Value =
                group.Key.DepartmentName;

            departmentSheet.Cell(departmentRow, 2).Value =
                group.Select(d => d.EmployeeId).Distinct().Count();

            departmentSheet.Cell(departmentRow, 3).Value =
                group.Sum(d => d.BaseSalary);

            departmentSheet.Cell(departmentRow, 4).Value =
                group.Sum(d => d.Allowance + d.Bonus);

            departmentSheet.Cell(departmentRow, 5).Value =
                group.Sum(d => d.Deduction);

            departmentSheet.Cell(departmentRow, 6).Value =
                group.Sum(d => d.NetSalary);

            departmentRow++;
        }

        // =====================================
        // SHEET 3: THEO THÁNG
        // =====================================
        var monthlySheet = workbook.Worksheets.Add("Theo tháng");

        string[] monthlyHeaders =
        {
            "Năm",
            "Tháng",
            "Tổng quỹ lương",
            "Lương thực nhận"
        };

        for (int i = 0; i < monthlyHeaders.Length; i++)
        {
            monthlySheet.Cell(1, i + 1).Value =
                monthlyHeaders[i];
        }

        var monthlyGroups = details
            .GroupBy(d => new
            {
                d.Payroll.PayrollYear,
                d.Payroll.PayrollMonth
            })
            .OrderBy(g => g.Key.PayrollYear)
            .ThenBy(g => g.Key.PayrollMonth);

        int monthlyRow = 2;

        foreach (var group in monthlyGroups)
        {
            monthlySheet.Cell(monthlyRow, 1).Value =
                group.Key.PayrollYear;

            monthlySheet.Cell(monthlyRow, 2).Value =
                group.Key.PayrollMonth;

            monthlySheet.Cell(monthlyRow, 3).Value =
                group.Sum(d => d.GrossSalary);

            monthlySheet.Cell(monthlyRow, 4).Value =
                group.Sum(d => d.NetSalary);

            monthlyRow++;
        }

        // =====================================
        // ĐỊNH DẠNG CÁC SHEET
        // =====================================
        foreach (var sheet in workbook.Worksheets)
        {
            var header = sheet.Row(
                sheet.Name == "Tổng quan" ? 3 : 1);

            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor =
                XLColor.LightBlue;

            sheet.Columns().AdjustToContents();
        }

        summarySheet.Range("B4:B7")
            .Style.NumberFormat.Format = "#,##0";

        departmentSheet.Range(
            2, 3,
            Math.Max(2, departmentRow - 1), 6)
            .Style.NumberFormat.Format = "#,##0";

        monthlySheet.Range(
            2, 3,
            Math.Max(2, monthlyRow - 1), 4)
            .Style.NumberFormat.Format = "#,##0";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"BaoCaoLuong_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        );
    }

    [HttpGet]
    public async Task<IActionResult> ReportsDiagnostics()
    {
        var payrolls = await _context.Payrolls
            .AsNoTracking()
            .OrderByDescending(p => p.PayrollYear)
            .ThenByDescending(p => p.PayrollMonth)
            .Select(p => new
            {
                p.PayrollId,
                p.PayrollTitle,
                p.PayrollMonth,
                p.PayrollYear,
                p.Status,
                p.FinalizedAt,
                detailCount = p.PayrollDetails.Count()
            })
            .ToListAsync();

        var result = new
        {
            totalPayrolls = payrolls.Count,
            approvedPayrolls = payrolls.Count(
                p => p.Status == "Approved"),
            finalizedPayrolls = payrolls.Count(
                p => p.FinalizedAt != null),
            eligiblePayrolls = payrolls.Count(
                 p => (p.Status == "Approved" ||
                  p.Status == "Paid")
                 && p.FinalizedAt != null),
            totalPayrollDetails = payrolls.Sum(
                p => p.detailCount),
            payrolls
        };

        return Json(result);
    }

    // =========================
    // API: DANH SÁCH NHÂN VIÊN
    // GET /Accountant/EmployeesData
    // =========================

    [HttpGet]
    public async Task<IActionResult> EmployeesData()
    {
        var employees = await _context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.EmployeeCode)
           .Select(e => new
           {
               id = e.EmployeeId,
               code = e.EmployeeCode,
               name = e.FullName,
               departmentName = e.Department != null
        ? e.Department.DepartmentName
        : null
           })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = employees
        });
    }

    // =========================
    // API: LƯU BẢNG LƯƠNG
    // POST /Accountant/SavePayroll
    // =========================

    [HttpPost]
    public async Task<IActionResult> SavePayroll(
        [FromBody] MBA_PayrollSaveRequest request)
    {
        if (request == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu gửi lên không hợp lệ."
            });
        }

        var command = new MBA_PayrollSaveCommand
        {
            PayrollTitle = request.PayrollTitle,
            PayrollMonth = request.PayrollMonth,
            PayrollYear = request.PayrollYear,
            PaymentDate = request.PaymentDate,
            EmployeeId = request.EmployeeId,

            BaseSalary = request.BaseSalary,
            Allowance = request.Allowance,
            Bonus = request.Bonus,
            OverTimePay = request.OvertimePay,
            OtherIncome = request.OtherIncome,

            SocialInsurance = request.SocialInsurance,
            HealthInsurance = request.HealthInsurance,
            UnemployeeInsurance = request.UnemploymentInsurance,
            PersonalIncomeTax = request.PersonalIncomeTax,
            Otherdeduction = request.OtherDeduction,

            TotalWorkDays = request.TotalWorkDays,
            PaidLeaveDays = request.PaidLeaveDays,

            PayrollNotes = request.PayrollNotes,
            DetailNotes = request.DetailNotes
        };

        var result = await _payrollService.SavePayrollAsync(command);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }
    // =========================
    // API: CẬP NHẬT CHI TIẾT BẢNG LƯƠNG
    // PUT /Accountant/UpdatePayroll
    // =========================

    [HttpPut]
    public async Task<IActionResult> UpdatePayroll(
        [FromBody] MBA_PayrollUpdateRequest request)
    {
        if (request == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu gửi lên không hợp lệ."
            });
        }

        var command = new MBA_PayrollSaveCommand
        {
            BaseSalary = request.BaseSalary,
            Allowance = request.Allowance,
            Bonus = request.Bonus,
            OverTimePay = request.OvertimePay,
            OtherIncome = request.OtherIncome,

            SocialInsurance = request.SocialInsurance,
            HealthInsurance = request.HealthInsurance,
            UnemployeeInsurance = request.UnemploymentInsurance,
            PersonalIncomeTax = request.PersonalIncomeTax,
            Otherdeduction = request.OtherDeduction,

            TotalWorkDays = request.TotalWorkDays,
            PaidLeaveDays = request.PaidLeaveDays,

            DetailNotes = request.DetailNotes
        };

        var result = await _payrollService.UpdatePayrollAsync(
            request.PayrollDetailId,
            command);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }
    // =========================
    // API: TẠO GIAO DỊCH THANH TOÁN
    // POST /Accountant/CreatePayment
    // =========================

    [HttpPost]
    public async Task<IActionResult> CreatePayment(
        [FromBody] MBA_PaymentCreateRequest request)
    {
        if (request == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu gửi lên không hợp lệ."
            });
        }

        var command = new MBA_PaymentCreateCommand
        {
            PayrollDetailId = request.PayrollDetailId,
            PaymentDate = request.PaymentDate,
            PaymentMethod = request.PaymentMethod,
            TransactionReference = request.TransactionReference,
            Notes = request.Notes
        };

        var result = await _paymentService.CreatePaymentAsync(command);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }

    // =========================
    // API: DANH SÁCH GIAO DỊCH THANH TOÁN
    // GET /Accountant/PaymentData
    // =========================

    [HttpGet]
    public async Task<IActionResult> PaymentData()
    {
        var payments = await _context.PayrollPayments
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                payrollPaymentId = p.PayrollPaymentId,

                employeeCode = p.PayrollDetail.Employee.EmployeeCode,
                employeeName = p.PayrollDetail.Employee.FullName,

                payrollMonth = p.PayrollDetail.Payroll.PayrollMonth,
                payrollYear = p.PayrollDetail.Payroll.PayrollYear,

                amount = p.Amount,
                paymentMethod = p.PaymentMethod,
                paymentDate = p.PaymentDate,
                status = p.Status,
                transactionReference = p.TransactionReference,
                notes = p.Notes
            })
            .ToListAsync();

        var statistics = new
        {
            totalAmount = payments.Sum(p => p.amount),

            paidAmount = payments
            .Where(p => p.status == "Paid")
            .Sum(p => p.amount),

            pendingAmount = payments
            .Where(p => p.status == "Pending" || p.status == "Processing")
            .Sum(p => p.amount),

            failedCount = payments.Count(p => p.status == "Failed")
        };

        return Json(new
        {
            success = true,
            data = payments,
            statistics
        });
    }
    // =====================================
    // API: XUẤT LỊCH SỬ THANH TOÁN EXCEL
    // GET /Accountant/ExportPayments
    // =====================================
    [HttpGet]
    public async Task<IActionResult> ExportPayments(
        string? fromDate,
        string? toDate,
        string? status,
        string? keyword)
    {
        var query = _context.PayrollPayments
            .AsNoTracking()
            .Include(p => p.PayrollDetail)
                .ThenInclude(d => d.Employee)
            .Include(p => p.PayrollDetail)
                .ThenInclude(d => d.Payroll)
            .AsQueryable();

        // Lọc từ ngày
        if (DateTime.TryParse(fromDate, out var startDate))
        {
            query = query.Where(p =>
                p.PaymentDate >= startDate.Date);
        }

        // Lọc đến ngày
        if (DateTime.TryParse(toDate, out var endDate))
        {
            var endExclusive = endDate.Date.AddDays(1);

            query = query.Where(p =>
                p.PaymentDate < endExclusive);
        }

        // Lọc trạng thái
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        // Tìm kiếm
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(p =>
                p.PayrollDetail.Employee.EmployeeCode.Contains(keyword) ||
                p.PayrollDetail.Employee.FullName.Contains(keyword) ||
                (p.TransactionReference != null &&
                 p.TransactionReference.Contains(keyword)));
        }

        var payments = await query
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Lịch sử thanh toán");

        string[] headers =
        {
        "Mã giao dịch",
        "Mã nhân viên",
        "Họ và tên",
        "Kỳ lương",
        "Số tiền",
        "Phương thức",
        "Ngày thanh toán",
        "Trạng thái",
        "Mã tham chiếu",
        "Ghi chú"
    };

        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var header = worksheet.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;

        int row = 2;

        foreach (var p in payments)
        {
            worksheet.Cell(row, 1).Value =
                $"PAY-{p.PayrollPaymentId:D6}";

            worksheet.Cell(row, 2).Value =
                p.PayrollDetail.Employee.EmployeeCode;

            worksheet.Cell(row, 3).Value =
                p.PayrollDetail.Employee.FullName;

            worksheet.Cell(row, 4).Value =
                $"{p.PayrollDetail.Payroll.PayrollMonth:00}/{p.PayrollDetail.Payroll.PayrollYear}";

            worksheet.Cell(row, 5).Value = p.Amount;
            worksheet.Cell(row, 6).Value = p.PaymentMethod;
            worksheet.Cell(row, 7).Value = p.PaymentDate;
            worksheet.Cell(row, 8).Value = p.Status;
            worksheet.Cell(row, 9).Value = p.TransactionReference ?? "";
            worksheet.Cell(row, 10).Value = p.Notes ?? "";

            row++;
        }

        // Định dạng dữ liệu
        worksheet.Column(5).Style.NumberFormat.Format = "#,##0";
        worksheet.Column(5).Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Right;

        worksheet.Column(7).Style.DateFormat.Format = "dd/MM/yyyy";

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"LichSuThanhToan_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        );
    }
    // =========================
    // API: CẬP NHẬT TRẠNG THÁI THANH TOÁN
    // POST /Accountant/UpdatePaymentStatus
    // =========================
    [HttpPost]
    public async Task<IActionResult> UpdatePaymentStatus(
        [FromBody] MBA_PaymentStatusUpdateRequest request)
    {
        if (request == null)
        {
            return BadRequest(new
            {
                success = false,
                message = "Dữ liệu gửi lên không hợp lệ."
            });
        }

        var result = await _paymentService.UpdatePaymentStatusAsync(
            request.PayrollPaymentId,
            request.Status);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }
    // =========================
    // API: GỬI BẢNG LƯƠNG CHỜ DUYỆT
    // POST /Accountant/SubmitPayrollForApproval
    // =========================
    [HttpPost]
    public async Task<IActionResult> SubmitPayrollForApproval(int payrollId)
    {
        var result = await _payrollService.SubmitPayrollForApprovalAsync(payrollId);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }

    // =========================
    // API: DUYỆT VÀ CHỐT BẢNG LƯƠNG
    // POST /Accountant/ApprovePayroll
    // =========================
    [HttpPost]
    public async Task<IActionResult> ApprovePayroll(int payrollId)
    {
        var result = await _payrollService.ApproveAndFinalizePayrollAsync(payrollId);

        if (!result.Success)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Message
            });
        }

        return Ok(new
        {
            success = true,
            message = result.Message
        });
    }
    // =========================
    // API: DANH SÁCH CHI TIẾT BẢNG LƯƠNG
    // GET /Accountant/PayrollData
    // =========================


    // =========================
    // API: DANH SÁCH CHI TIẾT BẢNG LƯƠNG
    // GET /MBA_Accountant/PayrollData
    // =========================

    [HttpGet]
    public async Task<IActionResult> PayrollData()
    {
        var payrollDetails = await _context.PayrollDetails
            .AsNoTracking()
            .OrderByDescending(d => d.Payroll.PayrollYear)
            .ThenByDescending(d => d.Payroll.PayrollMonth)
            .ThenBy(d => d.Employee.EmployeeCode)
            .Select(d => new
            {
                payrollId = d.PayrollId,
                payrollDetailId = d.PayrollDetailId,

                employeeCode = d.Employee.EmployeeCode,
                employeeName = d.Employee.FullName,

                departmentName = d.Employee.Department != null
                    ? d.Employee.Department.DepartmentName
                    : "Chưa phân phòng ban",

                payrollMonth = d.Payroll.PayrollMonth,
                payrollYear = d.Payroll.PayrollYear,

                baseSalary = d.BaseSalary,
                netSalary = d.NetSalary,

                status = d.Payroll.Status
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = payrollDetails
        });
    }


    // =========================
    // API: CHI TIẾT BẢNG LƯƠNG
    // GET /Accountant/PayrollDetailData?id=1
    // =========================

    [HttpGet]
    public async Task<IActionResult> PayrollDetailData(int id)
    {
        var detail = await _context.PayrollDetails
            .AsNoTracking()
            .Where(d => d.PayrollDetailId == id)
            .Select(d => new
            {
                payrollDetailId = d.PayrollDetailId,

                // Nhân viên
                employeeCode = d.Employee.EmployeeCode,
                employeeName = d.Employee.FullName,
                departmentName = d.Employee.Department != null
                    ? d.Employee.Department.DepartmentName
                    : "Chưa phân phòng ban",

                // Kỳ lương
                payrollMonth = d.Payroll.PayrollMonth,
                payrollYear = d.Payroll.PayrollYear,
                status = d.Payroll.Status,

                // Thu nhập
                baseSalary = d.BaseSalary,
                allowance = d.Allowance,
                bonus = d.Bonus,
                overtimePay = d.OvertimePay,
                otherIncome = d.OtherIncome,
                grossSalary = d.GrossSalary,

                // Khấu trừ
                socialInsurance = d.SocialInsurance,
                healthInsurance = d.HealthInsurance,
                unemploymentInsurance = d.UnemploymentInsurance,
                personalIncomeTax = d.PersonalIncomeTax,
                otherDeduction = d.OtherDeductions,
                deduction = d.Deduction,

                // Tổng hợp
                totalWorkDays = d.TotalWorkDays,
                paidLeaveDays = d.PaidLeaveDays,
                netSalary = d.NetSalary,

                notes = d.Notes
            })
            .FirstOrDefaultAsync();

        if (detail == null)
        {
            return NotFound(new
            {
                success = false,
                message = "Không tìm thấy chi tiết bảng lương."
            });
        }

        return Ok(new
        {
            success = true,
            data = detail
        });
    }
    // =========================
    // API: DANH SÁCH GIAO DỊCH THANH TOÁN
    // GET /Accountant/PaymentsData
    // =========================
    [HttpGet]
    public async Task<IActionResult> PaymentsData()
    {
        var payments = await _context.PayrollPayments
            .AsNoTracking()
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new
            {
                payrollPaymentId = p.PayrollPaymentId,
                payrollDetailId = p.PayrollDetailId,

                employeeCode = p.PayrollDetail.Employee.EmployeeCode,
                employeeName = p.PayrollDetail.Employee.FullName,

                payrollMonth = p.PayrollDetail.Payroll.PayrollMonth,
                payrollYear = p.PayrollDetail.Payroll.PayrollYear,

                amount = p.Amount,
                paymentMethod = p.PaymentMethod,
                paymentDate = p.PaymentDate,
                status = p.Status,
                transactionReference = p.TransactionReference
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = payments
        });
    }
    // =========================
    // API: DANH SÁCH NHÂN VIÊN ĐỦ ĐIỀU KIỆN THANH TOÁN
    // GET /Accountant/PaymentCandidatesData
    // =========================
    [HttpGet]
    public async Task<IActionResult> PaymentCandidatesData()
    {
        var candidates = await _context.PayrollDetails
            .AsNoTracking()
            .Where(d =>
                d.Payroll.Status == "Approved" &&
                d.Payroll.FinalizedAt != null &&
                !_context.PayrollPayments.Any(p =>
                    p.PayrollDetailId == d.PayrollDetailId))
            .OrderByDescending(d => d.Payroll.PayrollYear)
            .ThenByDescending(d => d.Payroll.PayrollMonth)
            .ThenBy(d => d.Employee.EmployeeCode)
            .Select(d => new
            {
                payrollDetailId = d.PayrollDetailId,
                employeeId = d.EmployeeId,
                employeeCode = d.Employee.EmployeeCode,
                employeeName = d.Employee.FullName,
                payrollMonth = d.Payroll.PayrollMonth,
                payrollYear = d.Payroll.PayrollYear,
                payrollTitle = d.Payroll.PayrollTitle,
                netSalary = d.NetSalary
            })
            .ToListAsync();

        return Json(new
        {
            success = true,
            data = candidates
        });
    }

}
