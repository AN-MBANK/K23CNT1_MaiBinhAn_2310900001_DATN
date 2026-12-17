using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models;
public class MBA_LoginViewModel
{
    [Required(ErrorMessage = "Vui long nhap email.")]
    [EmailAddress(ErrorMessage = " Email kong chinh xac")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = " Vui long nhap password")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
}

