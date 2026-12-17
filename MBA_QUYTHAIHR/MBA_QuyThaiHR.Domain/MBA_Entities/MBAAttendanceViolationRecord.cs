namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAAttendanceViolationRecord
{
    public int AttendanceViolationRecordId { get; set; }
    public int AttendanceRecordId { get; set; }
    public MBAAttendanceRecord AttendanceRecord { get; set; } = null!;
    public int? RuleId { get; set; }
    public MBAAttendanceViolationRule? Rule { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public string ViolationType { get; set; } = string.Empty; // Late, EarlyLeave, Absent, etc.
    //luu ban chup quy tac tai thoi diem phat sinh
    public string RuleCodeSnapshot { get; set; } = string.Empty;
    public string RuleNameSnapshot { get; set; } = string.Empty;
    public int ViolationMinutes { get; set; }
    public int MinMinutesSnapshot { get; set; }
    public int? MaxMinutesSnapshot { get; set; }
    public decimal AssessmentPercentSnapshot { get; set; }
    public DateTime ViolationDate { get; set; }

    //đang chờ xử lý, đã xác nhận, bị từ chối
    public string Status { get; set; } = "Pending"; // Pending, Confirmed, Rejected
    public string? Notes { get; set; }
    public string? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}