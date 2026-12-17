namespace MBA_QuyThaiHR.Domain.MBA_Entities;


    public class MBAContract
{
    public int ContractId { get; set; }
    public string ContractNumber { get; set; } = string.Empty;
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public string ContractType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal BaseSalary { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}