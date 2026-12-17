namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Payments;

public class MBA_PaymentCreateRequest
{
    public int PayrollDetailId { get; set; }

    public DateTime PaymentDate { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }
}