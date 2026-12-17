namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Payments;

public class MBA_PaymentStatusUpdateRequest
{
    public int PayrollPaymentId { get; set; }

    public string Status { get; set; } = string.Empty;
}