namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAAttendanceRecord
{
    public int AttendanceRecordId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public int QrAttendanceSessionId { get; set; }
    public MBAQrAttendanceSession QrAttendanceSession { get; set; } = null!;
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public int LateMinutes { get; set; }
    public int EarlyLeaveMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}