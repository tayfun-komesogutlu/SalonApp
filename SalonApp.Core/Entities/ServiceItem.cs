namespace SalonApp.Core.Entities;

public class ServiceItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal DefaultPrice { get; set; }
    public bool IsActive { get; set; } = true;
}
