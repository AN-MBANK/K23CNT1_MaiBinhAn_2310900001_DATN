using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Department;

public class MBA_UpdateDepartmentRequest
{
    [Required]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã phòng ban.")]
    [StringLength(20)]
    public string DepartmentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng ban.")]
    [StringLength(150)]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public int? ManagerEmployeeId { get; set; }

    public bool IsActive { get; set; }
}