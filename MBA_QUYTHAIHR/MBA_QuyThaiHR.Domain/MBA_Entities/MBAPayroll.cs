namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAPayroll
{
    public int PayrollId { get; set; }
    // thong tin ky luong
    public string PayrollTitle { get; set; } = string.Empty;
    public int PayrollMonth { get; set; }
    public int PayrollYear { get; set; }
    // thong tin lap va thanh toan
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateOnly? PaymentDate { get; set; }
    public DateTime? FinalizedAt { get; set; }
    // phong ban
    public int? DepartmentId { get; set; }
    public MBADepartment? Department { get; set; } 
    public string? Notes { get; set; }
    public string Status { get; set; } = "Draft"; // Draft, Finalized, Paid
    public ICollection<MBAPayrollDetail> PayrollDetails { get; set; } = new List<MBAPayrollDetail>();
}