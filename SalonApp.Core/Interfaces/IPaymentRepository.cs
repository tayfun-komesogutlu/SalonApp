using SalonApp.Core.Entities;

namespace SalonApp.Core.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(int id);
    Task<IEnumerable<Payment>> GetAllAsync();
    Task<int> AddAsync(Payment payment);
}
