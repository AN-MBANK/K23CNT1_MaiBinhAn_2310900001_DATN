using MBA_QuyThaiHR.Application.MBA_Payroll;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;

using Microsoft.EntityFrameworkCore;

namespace MBA_QuyThaiHR.Infrastructure.MBA_Payroll;


    public class MBA_PayrollService : IMBA_PayrollService
    {
        private readonly ApplicationDbContext _context;

        public MBA_PayrollService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message)> SavePayrollAsync(MBA_PayrollSaveCommand command)
        {
            // kiem tra thong tin ky luong
            if (string.IsNullOrWhiteSpace(command.PayrollTitle)) return (false, "vui long nhap ten bang luong");
            if (command.PayrollMonth < 1 || command.PayrollMonth > 12) return (false, "Thang luong khong hop le");
            if (command.PayrollYear < 2000 || command.PayrollYear > 9999) return (false, "Nam luong khong hop le");

            // Kiem tra cac khoan tien khong am

            var amounts = new[]
            {
                command.BaseSalary,
                command.Allowance,
                command.Bonus,
                command.OverTimePay,
                command.OtherIncome,
                command.SocialInsurance,
                command.HealthInsurance,
                command.UnemployeeInsurance,
                command.PersonalIncomeTax,
                command.Otherdeduction
            };

            if (amounts.Any(x => x < 0)) return (false, "cac khoan tien khong duoc am");
            if (command.TotalWorkDays < 0 || command.PaidLeaveDays < 0) return (false, "so ngay cong khong duoc am");
            if (command.PaidLeaveDays > command.TotalWorkDays) return (false, "Ngay nghi huong luong khong duoc qua tong ngay cong");

            // Tinh tong thu nhap, khau tru va thuc linh.
            decimal grossSalary =
                command.BaseSalary + command.Allowance + command.Bonus + command.OverTimePay + command.OtherIncome;
            decimal deduction =
                command.SocialInsurance + command.HealthInsurance + command.UnemployeeInsurance + command.PersonalIncomeTax + command.Otherdeduction;
            decimal netSalary = grossSalary - deduction;

            if (netSalary < 0) return (false, "Tong khau tru khong duoc qua tong thu nhap");

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Kiem tra nhan vien
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == command.EmployeeId && e.IsActive);

                if (employee == null) return (false, "Nhan vien khong ton tai hoac da ngung hoat dong");

                // Tim bang luong cua thang va nam
                var payroll = await _context.Payrolls.FirstOrDefaultAsync(p => p.PayrollMonth == command.PayrollMonth && p.PayrollYear == command.PayrollYear);

                if (payroll == null)
                {
                    // chua co bang luong thang nay thi tao  moi
                    payroll = new MBAPayroll
                    {
                        PayrollTitle = command.PayrollTitle.Trim(),
                        PayrollMonth = command.PayrollMonth,
                        PayrollYear = command.PayrollYear,
                        CreatedAt = DateTime.UtcNow,
                        PaymentDate = command.PaymentDate,
                        DepartmentId = null,
                        Status = "Draft",
                        Notes = command.PayrollNotes
                    };
                    _context.Payrolls.Add(payroll);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    //Khong cho pheps sua bang luong da chot
                    if (!string.Equals(payroll.Status, "Draft", StringComparison.OrdinalIgnoreCase) || payroll.FinalizedAt != null)
                    {
                        return (false, "Bang luong thang nay da duoc chot");

                    }
                    //Kiem tra nhan vien da co chi tiet luong chua

                    bool exists = await _context.PayrollDetails.AnyAsync(d => d.PayrollId == payroll.PayrollId && d.EmployeeId == command.EmployeeId);

                    if (exists) return (false, "nhan vien da co du lieu  luong trong thang nay");
                }

                // Tao chi tiet luong
                var detail = new MBAPayrollDetail
                {
                    PayrollId = payroll.PayrollId,
                    EmployeeId = command.EmployeeId,

                    BaseSalary = command.BaseSalary,
                    Allowance = command.Allowance,
                    Bonus = command.Bonus,
                    OvertimePay = command.OverTimePay,
                    OtherIncome = command.OtherIncome,

                    SocialInsurance = command.SocialInsurance,
                    HealthInsurance = command.HealthInsurance,
                    UnemploymentInsurance = command.UnemployeeInsurance,
                    PersonalIncomeTax = command.PersonalIncomeTax,
                    OtherDeductions = command.Otherdeduction,

                    GrossSalary = grossSalary,
                    Deduction = deduction,
                    NetSalary = netSalary,

                    TotalWorkDays = command.TotalWorkDays,
                    PaidLeaveDays = command.PaidLeaveDays,

                    Notes = command.DetailNotes
                };
                _context.PayrollDetails.Add(detail);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, "Luu du lieu bang luong thanh cong");
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                return (false, "Khong the luu tru. Co the du lieu da bi trung hoac vi pham rang  buoc Database");

            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        public async Task<(bool Success, string Message)> UpdatePayrollAsync(int payrollDetailId, MBA_PayrollSaveCommand command)
        {
            // Kiem tra du lieu dau vao
            if (command.BaseSalary < 0 ||
                command.Allowance < 0 ||
                command.Bonus < 0 ||
                command.OverTimePay < 0 ||
                command.SocialInsurance < 0 ||
                command.HealthInsurance < 0 ||
                command.UnemployeeInsurance < 0 ||
                command.PersonalIncomeTax < 0 ||
                command.Otherdeduction < 0)
            {
                return (false, "Cac khoan tien khong duoc am");
            }

            if (command.TotalWorkDays < 0 || command.PaidLeaveDays < 0) return (false, "So ngay cong khong duoc am");

            if (command.PaidLeaveDays > command.TotalWorkDays) return (false, "ngay nghi huong luong khoang vuot qua tong ngay cong");

            //Tinh toan lai bang luong
            decimal grossSalary =
                command.BaseSalary + command.Allowance + command.Bonus + command.OverTimePay + command.OtherIncome;
            decimal deduction =
                command.SocialInsurance + command.HealthInsurance + command.UnemployeeInsurance + command.PersonalIncomeTax + command.Otherdeduction;
            decimal netSalary = grossSalary - deduction;

            if (netSalary < 0) return (false, "Tong khau tru khong duoc vuot qua tong thu nhap");

            await using var trasaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // tim chi tiet bang luong 
                var detail = await _context.PayrollDetails.Include(d => d.Payroll).FirstOrDefaultAsync(d => d.PayrollDetailId == payrollDetailId);

                if (detail == null) return (false, "Khong tim thay chi tiet bang luong");

                //Chi duoc su trong bang luong nhap
                if (!string.Equals(detail.Payroll.Status, "Draft", StringComparison.OrdinalIgnoreCase) || detail.Payroll.FinalizedAt != null)
                {
                    return (false, "Bang luong da duoc chot khong the chinh sua");
                }

                //cap nhat cac khoan thu nhap
                detail.BaseSalary = command.BaseSalary;
                detail.Allowance = command.Allowance;
                detail.Bonus = command.Bonus;
                detail.OvertimePay = command.OverTimePay;
                detail.OtherIncome = command.OtherIncome;

                // cap nhat cac khoan khau tru 
                detail.SocialInsurance = command.SocialInsurance;
                detail.HealthInsurance = command.HealthInsurance;
                detail.UnemploymentInsurance = command.UnemployeeInsurance;
                detail.PersonalIncomeTax = command.PersonalIncomeTax;
                detail.OtherDeductions = command.Otherdeduction;

                //cap nhat tong hop
                detail.NetSalary = netSalary;
                detail.GrossSalary = grossSalary;
                detail.Deduction = deduction;

                detail.TotalWorkDays = command.TotalWorkDays;
                detail.PaidLeaveDays = command.PaidLeaveDays;

                detail.Notes = command.DetailNotes;

                await _context.SaveChangesAsync();
                await trasaction.CommitAsync();

                return (true, "Cap nhat bang luong thanh cong");
            }
            catch (DbUpdateException)
            {
                await trasaction.RollbackAsync();

                return (false, "Khong the cap nhat du lieu bang luong");
            }
            catch
            {
                await trasaction.RollbackAsync();
                throw;
            }
        }
        public async Task<(bool Success, string Message)> SubmitPayrollForApprovalAsync(int payrollId)
        {
            var payroll = await _context.Payrolls.Include(p => p.PayrollDetails).FirstOrDefaultAsync(p => p.PayrollId == payrollId);

            if (payroll == null) return (false, "Khong tim thay bang luong");
            if (payroll.Status != "Draft" || payroll.FinalizedAt != null) return (false, "Chi bang luong nhap moi duoc phe duyet");
            if (!payroll.PayrollDetails.Any()) return (false, "Bang luong chua co du lieu nhan vien");

            payroll.Status = "Pending";

            await _context.SaveChangesAsync();

            return (true, " Da gui bang luong cho duyet");
        }

        public async Task<(bool Success, string Message)> ApproveAndFinalizePayrollAsync(int payrollId)
        {
            var payroll = await _context.Payrolls.Include(p => p.PayrollDetails).FirstOrDefaultAsync(p => p.PayrollId == payrollId);

            if (payroll == null) return (false, "Khong tim thay bang luong");
            if (payroll.Status != "Pending" || payroll.FinalizedAt != null) return (false, "Chi bang luong cho duyet moi duoc duyet");
            if (!payroll.PayrollDetails.Any()) return (false, "bang luong chua co du lieu cua nhan vien");

            payroll.Status = "Approved";
            payroll.FinalizedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return (true, "Da duyet va chot bang luong");
        }
    }
