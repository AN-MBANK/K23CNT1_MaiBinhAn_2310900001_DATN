namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAPayrollDetail
{
    public int PayrollDetailId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public int PayrollId { get; set; }
    public MBAPayroll Payroll { get; set; } = null!;
    // thu nhap 
    public decimal BaseSalary { get; set; }
    public decimal Allowance { get; set; }
    public decimal Bonus { get; set; }
   public decimal OvertimePay { get; set; }
    public decimal OtherIncome { get; set; }
    //cac khoan khau tru 
    public decimal SocialInsurance { get; set; }
    public decimal HealthInsurance { get; set; }
    public decimal UnemploymentInsurance { get; set; }
    public decimal PersonalIncomeTax { get; set; }
    public decimal OtherDeductions { get; set; }
    // tong ket
     public decimal Deduction { get; set; }
    public decimal TotalWorkDays { get; set; }
    public decimal PaidLeaveDays { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal NetSalary { get; set; }
    public string? Notes { get; set; }
}