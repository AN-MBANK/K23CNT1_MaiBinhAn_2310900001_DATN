
namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Approval
{
    public class MBA_ApprovalHistoryRow
    {
        public int Id { get; set; }

        public string Type { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string EmployeeCode { get; set; } = string.Empty;

        public string RequestType { get; set; } = string.Empty;

        public DateTime SubmittedAt { get; set; }

        public string? ProcessorUserId { get; set; }

        public string ProcessedBy { get; set; } = string.Empty;

        public DateTime ProcessedAt { get; set; }

        public string Status { get; set; } = string.Empty;

        public string Detail { get; set; } = string.Empty;

        public string? ApprovalNote { get; set; }
    }
}
