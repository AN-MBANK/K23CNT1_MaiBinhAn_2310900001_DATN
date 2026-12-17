namespace MBA_QuyThaiHR.Domain.MBA_Entities;


    public class MBAHoliday
{
    public int HolidayId { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public DateOnly HolidayDate { get; set; }
    public bool IsPaid { get; set; } = true;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}