using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Approval;

public class MBA_ApprovalDecisionRequest
{
    [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự.")]
    public string? Note { get; set; }
}