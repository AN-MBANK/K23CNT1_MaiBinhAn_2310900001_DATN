using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Shift;

public class MBA_ShiftRequest
{
    public int ShiftId { get; set; }

    [Required]
    [StringLength(20)]
    public string ShiftCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ShiftName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string StartTime { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string EndTime { get; set; } = string.Empty;

    [Range(0, 720)]
    public int BreakMinutes { get; set; }

    [Range(0, 720)]
    public int LateGraceMinutes { get; set; }

    [Range(0, 720)]
    public int EarlyLeaveGraceMinutes { get; set; }

    public bool IsOvernight { get; set; }

    public bool IsActive { get; set; } = true;
}