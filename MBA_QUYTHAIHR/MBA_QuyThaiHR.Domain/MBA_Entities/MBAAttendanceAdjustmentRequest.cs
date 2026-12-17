namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAAttendanceAdjustmentRequest
{
    public int AdjustmentRequestId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public int AttendanceRecordId { get; set; }
    public MBAAttendanceRecord AttendanceRecord { get; set; } = null!;
    //Thoi gian cham cong
    public DateTime OriginalCheckInTime { get; set; }
    public DateTime? OriginalCheckOutTime { get; set; }
    // thoi gian nhan vien de nghi dieu chinh
    public DateTime RequestedCheckInTime { get; set; }
    public DateTime? RequestedCheckOutTime { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
    public string? ProcessedByUserId { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ApprovalNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}