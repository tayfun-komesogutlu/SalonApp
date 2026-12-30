using SalonApp.Core.Enums;

namespace SalonApp.Core.Entities;

public class Payment
{
    public int Id { get; set; }
    public int? AppointmentId { get; set; }
    public decimal OriginalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string? DiscountNote { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
}
