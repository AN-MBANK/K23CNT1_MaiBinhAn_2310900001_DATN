
using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Employee;

public class MBA_CreateEmployeeRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã nhân viên.")]
    [StringLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    public DateTime? DateOfBirth { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày vào làm.")]
    public DateTime HireDate { get; set; }

    public int? DepartmentId { get; set; }

    public int? PositionId { get; set; }

    public bool IsActive { get; set; } = true;
}
