using SalonApp.Core.Entities;

namespace SalonApp.Core.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id);
    Task<IEnumerable<Product>> GetAllAsync();
    Task<IEnumerable<Product>> GetLowStockAsync();
    Task<int> AddAsync(Product product);
    Task UpdateAsync(Product product);
    Task DeleteAsync(int id);
    Task AddStockMovementAsync(StockMovement movement);
    Task<IEnumerable<StockMovement>> GetStockMovementsByProductIdAsync(int productId);
}
