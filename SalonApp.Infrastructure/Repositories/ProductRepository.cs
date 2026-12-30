using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;
using SalonApp.Core.Entities;
using SalonApp.Core.Interfaces;

namespace SalonApp.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Products WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { Id = id });
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Products ORDER BY Name ASC";
        return await connection.QueryAsync<Product>(sql);
    }

    public async Task<IEnumerable<Product>> GetLowStockAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Products WHERE StockQuantity <= CriticalLevel AND IsActive = 1 ORDER BY StockQuantity ASC";
        return await connection.QueryAsync<Product>(sql);
    }

    public async Task<int> AddAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO Products (Name, SkuOrBarcode, SalePrice, StockQuantity, CriticalLevel, IsForSale, IsActive)
            VALUES (@Name, @SkuOrBarcode, @SalePrice, @StockQuantity, @CriticalLevel, @IsForSale, @IsActive);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            product.Name,
            product.SkuOrBarcode,
            product.SalePrice,
            product.StockQuantity,
            product.CriticalLevel,
            IsForSale = product.IsForSale ? 1 : 0,
            IsActive = product.IsActive ? 1 : 0
        });
    }

    public async Task UpdateAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE Products 
            SET Name = @Name,
                SkuOrBarcode = @SkuOrBarcode,
                SalePrice = @SalePrice,
                StockQuantity = @StockQuantity,
                CriticalLevel = @CriticalLevel,
                IsForSale = @IsForSale,
                IsActive = @IsActive
            WHERE Id = @Id";

        await connection.ExecuteAsync(sql, new
        {
            product.Id,
            product.Name,
            product.SkuOrBarcode,
            product.SalePrice,
            product.StockQuantity,
            product.CriticalLevel,
            IsForSale = product.IsForSale ? 1 : 0,
            IsActive = product.IsActive ? 1 : 0
        });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Products WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    public async Task AddStockMovementAsync(StockMovement movement)
    {
        using var connection = _connectionFactory.CreateConnection();
        if (connection is SqliteConnection sqliteConn)
        {
            using var transaction = sqliteConn.BeginTransaction();
            try
            {
                const string insertSql = @"
                    INSERT INTO StockMovements (ProductId, QuantityChange, MovementType, ReferenceId, Note, CreatedAt)
                    VALUES (@ProductId, @QuantityChange, @MovementType, @ReferenceId, @Note, @CreatedAt);";

                await sqliteConn.ExecuteAsync(insertSql, new
                {
                    movement.ProductId,
                    movement.QuantityChange,
                    MovementType = (int)movement.MovementType,
                    movement.ReferenceId,
                    movement.Note,
                    CreatedAt = movement.CreatedAt.ToString("o")
                }, transaction);

                const string updateSql = @"
                    UPDATE Products 
                    SET StockQuantity = StockQuantity + @QuantityChange
                    WHERE Id = @ProductId;";

                await sqliteConn.ExecuteAsync(updateSql, new
                {
                    movement.ProductId,
                    movement.QuantityChange
                }, transaction);

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        else
        {
            // Fallback non-sqlite or standard IDbConnection transaction
            using var transaction = connection.BeginTransaction();
            try
            {
                const string insertSql = @"
                    INSERT INTO StockMovements (ProductId, QuantityChange, MovementType, ReferenceId, Note, CreatedAt)
                    VALUES (@ProductId, @QuantityChange, @MovementType, @ReferenceId, @Note, @CreatedAt);";

                await connection.ExecuteAsync(insertSql, new
                {
                    movement.ProductId,
                    movement.QuantityChange,
                    MovementType = (int)movement.MovementType,
                    movement.ReferenceId,
                    movement.Note,
                    CreatedAt = movement.CreatedAt.ToString("o")
                }, transaction);

                const string updateSql = @"
                    UPDATE Products 
                    SET StockQuantity = StockQuantity + @QuantityChange
                    WHERE Id = @ProductId;";

                await connection.ExecuteAsync(updateSql, new
                {
                    movement.ProductId,
                    movement.QuantityChange
                }, transaction);

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    public async Task<IEnumerable<StockMovement>> GetStockMovementsByProductIdAsync(int productId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM StockMovements WHERE ProductId = @ProductId ORDER BY CreatedAt DESC";
        return await connection.QueryAsync<StockMovement>(sql, new { ProductId = productId });
    }
}
