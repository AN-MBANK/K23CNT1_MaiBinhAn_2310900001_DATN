namespace MBA_QuyThaiHR.Domain.MBA_Entities;

    public class MBAEmployee
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    // lien ket tai khoan nguoi dung- AspNetCore Identity - identityUser
    public string? UserId { get; set; }
    // khoa noai -> phong ban
    public int? DepartmentId { get; set; }
    public MBADepartment? Department { get; set; }
    //khoa ngoai -> chuc vu
    public int? PositionId { get; set; }
    public MBAPosition? Position { get; set; }
}
    