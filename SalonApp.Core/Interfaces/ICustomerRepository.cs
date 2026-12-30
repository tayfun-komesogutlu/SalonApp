using SalonApp.Core.Entities;

namespace SalonApp.Core.Interfaces;

public interface ICustomerRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<IEnumerable<User>> GetAllCustomersAsync();
    Task<int> AddAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(int id);
}
