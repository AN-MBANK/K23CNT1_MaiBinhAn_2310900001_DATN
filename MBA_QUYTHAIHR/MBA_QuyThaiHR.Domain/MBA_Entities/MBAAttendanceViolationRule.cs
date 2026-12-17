
namespace MBA_QuyThaiHR.Domain.MBA_Entities
{
    public class MBAAttendanceViolationRule
    {
        public int RuleId { get; set; }

        // den muon, ve som , ko checkout.
        public string ViolationType { get; set; } = string.Empty; // Late, EarlyLeave, Absent, etc.
        public string RuleCode { get; set; } = string.Empty;
        public string RuleName { get; set; } = string.Empty;

        // khun thoi gian vi pham
        public int MinMinutes { get; set; }
        public int? MaxMinutes { get; set; }
        // muc danh gia vi pham, ko phai ty le tru luong, ma la muc danh gia vi pham, de tinh toan tien phat
        public decimal AssessmentPercent { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
        public DateTime? EffectiveTo { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; }
        public ICollection<MBAAttendanceViolationRecord> AttendanceViolationRecords { get; set; } = new List<MBAAttendanceViolationRecord>();
    }   
}
