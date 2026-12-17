using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Department;

public class MBA_CreateDepartmentRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã phòng ban.")]
    [StringLength(20, ErrorMessage = "Mã phòng ban tối đa 20 ký tự.")]
    public string DepartmentCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng ban.")]
    [StringLength(150, ErrorMessage = "Tên phòng ban tối đa 150 ký tự.")]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? Description { get; set; }

    public int? ManagerEmployeeId { get; set; }

    public bool IsActive { get; set; } = true;
}