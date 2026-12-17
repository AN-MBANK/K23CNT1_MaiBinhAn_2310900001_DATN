namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAPayrollPayment
{
    public int PayrollPaymentId { get; set; }
    public int PayrollDetailId { get; set; }
    public MBAPayrollDetail PayrollDetail { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}