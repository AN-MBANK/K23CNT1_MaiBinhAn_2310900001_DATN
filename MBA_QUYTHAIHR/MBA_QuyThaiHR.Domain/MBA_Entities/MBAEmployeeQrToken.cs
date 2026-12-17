namespace MBA_QuyThaiHR.Domain.MBA_Entities;


    public class MBAEmployeeQrToken
{
    public int QrTokenId { get; set; }
    public int EmployeeId { get; set; }
    public MBAEmployee Employee { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
}