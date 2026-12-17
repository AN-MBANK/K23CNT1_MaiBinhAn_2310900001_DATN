namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAQrAttendanceSession
{
    public int QrAttendanceSessionId { get; set; }
    public string SessionCode { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsActive { get; set; } = true;
    public string? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}