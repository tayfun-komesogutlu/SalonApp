using SalonApp.Core.Entities;

namespace SalonApp.Core.Interfaces;

public interface ICustomerRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<IEnumerable<User>> GetAllCustomersAsync();
    Task<IEnumerable<User>> SearchAsync(string searchTerm);
    Task<int> AddAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(int id);

    Task<int> AddTechnicalNoteAsync(TechnicalNote note);
    Task<IEnumerable<TechnicalNote>> GetTechnicalNotesByCustomerIdAsync(int customerId);
    Task<TechnicalNote?> GetTechnicalNoteByIdAsync(int id);
    Task DeleteTechnicalNoteAsync(int id);
}
