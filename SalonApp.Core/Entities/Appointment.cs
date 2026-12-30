using SalonApp.Core.Enums;

namespace SalonApp.Core.Entities;

public class Appointment
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int StaffId { get; set; }
    public int ServiceId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
