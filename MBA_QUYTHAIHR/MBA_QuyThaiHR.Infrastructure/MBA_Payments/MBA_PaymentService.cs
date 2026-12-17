
using MBA_QuyThaiHR.Application.MBA_Payments;
using MBA_QuyThaiHR.Domain.MBA_Entities;
using MBA_QuyThaiHR.Infrastructure.MBA_Data;
using Microsoft.EntityFrameworkCore;

namespace MBA_QuyThaiHR.Infrastructure.MBA_Payments;

public class MBA_PaymentService : IMBA_PaymentService
{
    private readonly ApplicationDbContext _context;

    public MBA_PaymentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string Message)> CreatePaymentAsync( MBA_PaymentCreateCommand command)
    {
        if (command.PayrollDetailId <= 0) return (false, "Dong luong khong chinh xac.");

        if (string.IsNullOrWhiteSpace(command.PaymentMethod)) return (false, "Vui long chon phuong thuc thanh toan.");

        if (command.PaymentDate == default) return (false, "Ngay thanh toan khong hop le.");

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var payrollDetail = await _context.PayrollDetails.Include(d => d.Payroll).FirstOrDefaultAsync(d => d.PayrollDetailId == command.PayrollDetailId);

            if (payrollDetail == null) return (false, "khong tim thay dong long");

            if (payrollDetail.Payroll.Status != "Approved" || payrollDetail.Payroll.FinalizedAt == null)
            {
                return (false, "ky luong chua duoc duyet hoac chua duoc chot");
            }

            var existingPayment = await _context.PayrollPayments.AnyAsync(p => p.PayrollDetailId == command.PayrollDetailId);

            if (existingPayment) return (false, "Dong luong nay da co giao dinch thanh toan");

            var payment = new MBAPayrollPayment
            {
                PayrollDetailId = command.PayrollDetailId,
                Amount = payrollDetail.NetSalary,
                PaymentDate = command.PaymentDate,
                PaymentMethod = command.PaymentMethod.Trim(),
                Status = "Pending",
                TransactionReference = string.IsNullOrWhiteSpace(command.TransactionReference)? null: command.TransactionReference.Trim(), 
                Notes = command.Notes,
                CreatedAt = DateTime.UtcNow
            };
            _context.PayrollPayments.Add(payment);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, " Tao giao thanh toan thanh cong");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return (false, "Khong the tao giao dich. Vui long kiem tra du lieu hoac giao dich bi trung.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task <(bool Success, string Message)> UpdatePaymentStatusAsync(int payrollPaymentId, string status)
    {
        if (payrollPaymentId <= 0) return (false, "Giao dich thanh toan khong hop le.");

        var allowedStatuses = new[] { "Pending", "Processing", "Paid", "Failed" };

        if (string.IsNullOrWhiteSpace(status) || !allowedStatuses.Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            return (false, " Trang thai thanh toan khong hop le.");
        }
        var payment = await _context.PayrollPayments.Include(p => p.PayrollDetail).ThenInclude(d => d.Payroll).FirstOrDefaultAsync(p => p.PayrollPaymentId == payrollPaymentId);

        if (payment == null) return (false, "Khon tim thay giao dich thanh toan.");
        if (payment.Status == "Paid") return (false, "Giao dich thanh toan thanh cong. khong the thay doi.");

        var newStatus = allowedStatuses.First(s => string.Equals(s, status.Trim(), StringComparison.OrdinalIgnoreCase));

        // kiem tr luong chuyen trang thai
        var allowedTransitions = payment.Status switch
        {
            "Pending" => new[] { "Proccessing", "Failed" },
            "Processing" => new[] { "Paid", "Failed" },
            "Failed" => new[] { "Pending", "Proccessing" },
            _ => Array.Empty<string>()
        };
        
        if (!allowedStatuses.Contains(newStatus, StringComparer.OrdinalIgnoreCase))
        {
            return (false, $"Khong the chuyen giao dich tu {payment.Status} sang {newStatus}.");
        }

        payment.Status = newStatus;

        // Luu trang thai giao dich
        await _context.SaveChangesAsync();

        // Chi chuyen ky luong sang Paid khi tat ca nhan vien trong ky luong deu da duoc thanh toan thanh cong.
        if( newStatus == "Paid")
        {
            var payrollId = payment.PayrollDetail.PayrollId;
            var detailIds = await _context.PayrollDetails.Where(d => d.PayrollId == payrollId).Select(d => d.PayrollDetailId).ToListAsync();
            var paidCount = await _context.PayrollPayments.CountAsync(p => detailIds.Contains(p.PayrollDetailId) && p.Status == "Paid");
            if (detailIds.Count > 0 && paidCount == detailIds.Count)
            {
                payment.PayrollDetail.Payroll.Status = "Paid";
                await _context.SaveChangesAsync();
            }
            
        }
        return (true, "Cap nhat trang thai giao dch thanh cong");

    }
}
