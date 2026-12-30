using SalonApp.Core.Entities;
using SalonApp.Core.Enums;

namespace SalonApp.Core.Interfaces;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(int id);
    Task<IEnumerable<Appointment>> GetAllAsync();
    Task<IEnumerable<Appointment>> GetByDateRangeAndStaffAsync(DateTime startDate, DateTime endDate, int? staffId = null);
    Task<int> AddAsync(Appointment appointment);
    Task UpdateAsync(Appointment appointment);
    Task UpdateStatusAsync(int id, AppointmentStatus status);
    Task DeleteAsync(int id);
    Task<bool> HasConflictAsync(int staffId, DateTime startTime, DateTime endTime, int? excludeAppointmentId = null);
}
