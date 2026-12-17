namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBASchedule
{
    public int ScheduleId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public int ShiftId { get; set; }
    public MBAWorkShift Shift { get; set; } = null!;
    public DateOnly WorkDate { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}