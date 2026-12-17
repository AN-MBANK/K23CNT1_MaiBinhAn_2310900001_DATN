

namespace MBA_QuyThaiHR.Application.MBA_Payroll;

public class MBA_PayrollSaveCommand
{
    public string PayrollTitle { get; set; } = string.Empty;
    public int PayrollMonth { get; set; }
    public int PayrollYear { get; set; }
    public DateOnly? PaymentDate { get; set; }
    public int EmployeeId { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal Allowance { get; set; }
    public decimal Bonus { get; set; }
    public decimal OverTimePay { get; set; }
    public decimal OtherIncome { get; set; }

    public decimal SocialInsurance { get; set; }
    public decimal HealthInsurance { get; set; }
    public decimal UnemployeeInsurance { get; set; }
    public decimal PersonalIncomeTax { get; set; }
    public decimal Otherdeduction { get; set; }

    public decimal TotalWorkDays { get; set; }
    public decimal PaidLeaveDays { get; set; }

    public string? PayrollNotes { get; set; }
    public string? DetailNotes { get; set; }
}
