namespace SalonApp.Core.Entities;

public class TechnicalNote
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int? AppointmentId { get; set; }
    public DateTime RecordDate { get; set; } = DateTime.UtcNow;
    public string FormulaText { get; set; } = string.Empty;
    public string? ExtraNotes { get; set; }
    public string? ImageRelativePath { get; set; }
}
