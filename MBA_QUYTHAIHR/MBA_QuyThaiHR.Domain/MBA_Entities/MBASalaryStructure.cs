namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBASalaryStructure
{
    public int SalaryStructureId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public decimal BaseSalary { get; set; }
    public decimal Allowances { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}