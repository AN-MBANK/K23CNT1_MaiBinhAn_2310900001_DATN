namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAWorkShift
{ 
    public int ShiftId { get; set; }

    public string ShiftCode { get; set; } = string.Empty;
    public string ShiftName { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int BreakMinutes { get; set; }
    public int LateGraceMinutes { get; set; }
    public int EarlyLeaveGraceMinutes { get; set; }
    public bool IsOvernight { get; set; }
    public bool IsActive { get; set; } = true;
}