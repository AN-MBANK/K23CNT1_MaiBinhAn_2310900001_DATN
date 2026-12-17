
namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Contract;

public class MBA_ContractRequest
{
    public string ContractNumber { get; set; } = string.Empty;

    public int EmployeeId { get; set; }

    public string ContractType { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public decimal BaseSalary { get; set; }

    public string? Notes { get; set; }
}
