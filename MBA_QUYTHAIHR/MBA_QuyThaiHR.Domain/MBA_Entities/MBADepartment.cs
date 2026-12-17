namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBADepartment
{
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    // truong  phong
    public int? ManagerEmployeeId { get; set; }
    public MBAEmployee? Manager { get; set; }
    // quan he: 1 phong co N nhan vien
    public ICollection<MBAEmployee> Employees { get; set; } = new List<MBAEmployee>();
}
