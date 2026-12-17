
using System.ComponentModel.DataAnnotations;

namespace MBA_QuyThaiHR.Web.MBA_Models.MBA_Attendance;

public class MBA_AttendanceViolationRuleRequest
{
    public int RuleId { get; set; }

    [Required]
    [StringLength(30)]
    public string ViolationType { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string RuleCode { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string RuleName { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int MinMinutes { get; set; }

    [Range(0, int.MaxValue)]
    public int? MaxMinutes { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal AssessmentPercent { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;

    public DateTime? EffectiveTo { get; set; }
}
