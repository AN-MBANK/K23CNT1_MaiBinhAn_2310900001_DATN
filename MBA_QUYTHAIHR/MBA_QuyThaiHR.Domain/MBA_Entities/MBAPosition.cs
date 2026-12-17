namespace MBA_QuyThaiHR.Domain.MBA_Entities;

public class MBAPosition
{
    public int PositionId { get; set; }
    public string PositionCode { get; set; } = string.Empty;
    public string PositionName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    // 1 chuc vu - N nhan vien
    public ICollection<MBAEmployee> Employees { get; set; } = new List<MBAEmployee>();
}