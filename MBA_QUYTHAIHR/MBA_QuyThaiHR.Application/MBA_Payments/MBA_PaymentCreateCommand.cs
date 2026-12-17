
namespace MBA_QuyThaiHR.Application.MBA_Payments;

public class MBA_PaymentCreateCommand
{
    public int PayrollDetailId { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
}
