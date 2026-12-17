namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Payroll;

public class MBA_PayrollUpdateRequest
{
    public int PayrollDetailId { get; set; }

    public decimal BaseSalary { get; set; }
    public decimal Allowance { get; set; }
    public decimal Bonus { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal OtherIncome { get; set; }

    public decimal SocialInsurance { get; set; }
    public decimal HealthInsurance { get; set; }
    public decimal UnemploymentInsurance { get; set; }
    public decimal PersonalIncomeTax { get; set; }
    public decimal OtherDeduction { get; set; }

    public decimal TotalWorkDays { get; set; }
    public decimal PaidLeaveDays { get; set; }

    public string? DetailNotes { get; set; }
}