
namespace MBA_QuyThaiHR.Application.MBA_Payments;

public interface IMBA_PaymentService
{
    Task<(bool Success, string Message)> CreatePaymentAsync(MBA_PaymentCreateCommand command);

    Task<(bool Success, string Message)> UpdatePaymentStatusAsync(int payrollPaymentId, string status);
}
