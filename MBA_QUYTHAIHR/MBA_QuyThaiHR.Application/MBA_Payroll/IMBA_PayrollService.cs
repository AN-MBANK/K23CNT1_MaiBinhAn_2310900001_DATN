
namespace MBA_QuyThaiHR.Application.MBA_Payroll;

public interface IMBA_PayrollService
{
    Task<(bool Success, string Message)> SavePayrollAsync(MBA_PayrollSaveCommand command);
    Task<(bool Success, string Message)> UpdatePayrollAsync(int payrollDetailId, MBA_PayrollSaveCommand command);

    Task<(bool Success, string Message)> SubmitPayrollForApprovalAsync(int payrollId);

    Task<(bool Success, string Message)> ApproveAndFinalizePayrollAsync(int payrollId);

}
