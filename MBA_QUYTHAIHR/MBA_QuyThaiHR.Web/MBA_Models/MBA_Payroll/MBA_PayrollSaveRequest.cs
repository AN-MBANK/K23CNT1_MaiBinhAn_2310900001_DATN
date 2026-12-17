
namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Payroll;

public class MBA_PayrollSaveRequest
{
    public string PayrollTitle { get; set; } = string.Empty;

    public int PayrollMonth { get; set; }
    public int PayrollYear { get; set; }

    public DateOnly? PaymentDate { get; set; }
    public int? DepartmentId { get; set; }
    public int EmployeeId { get; set; }

    // Thu nhập
    public decimal BaseSalary { get; set; }
    public decimal Allowance { get; set; }
    public decimal Bonus { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal OtherIncome { get; set; }

    // Khấu trừ
    public decimal SocialInsurance { get; set; }
    public decimal HealthInsurance { get; set; }
    public decimal UnemploymentInsurance { get; set; }
    public decimal PersonalIncomeTax { get; set; }
    public decimal OtherDeduction { get; set; }

    // Ngày công
    public decimal TotalWorkDays { get; set; }
    public decimal PaidLeaveDays { get; set; }

    public string? PayrollNotes { get; set; }
    public string? DetailNotes { get; set; }
}
