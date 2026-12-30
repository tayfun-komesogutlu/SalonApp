using SalonApp.Core.Entities;

namespace SalonApp.Core.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id);
    Task<IEnumerable<Product>> GetAllAsync();
    Task<int> AddAsync(Product product);
    Task UpdateAsync(Product product);
    Task DeleteAsync(int id);
    Task UpdateStockAsync(int productId, int quantityChange, int movementType, string? note = null);
}
