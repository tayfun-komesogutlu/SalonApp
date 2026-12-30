using System.Data;
using Dapper;
using SalonApp.Core.Entities;
using SalonApp.Core.Enums;
using SalonApp.Core.Interfaces;

namespace SalonApp.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public CustomerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Users WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Id = id });
    }

    public async Task<IEnumerable<User>> GetAllCustomersAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Users WHERE Role = @CustomerRole ORDER BY FullName ASC";
        return await connection.QueryAsync<User>(sql, new { CustomerRole = (int)UserRole.Customer });
    }

    public async Task<IEnumerable<User>> SearchAsync(string searchTerm)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            SELECT * FROM Users 
            WHERE Role = @CustomerRole 
              AND (FullName LIKE @SearchTerm OR Phone LIKE @SearchTerm)
            ORDER BY FullName ASC";

        var term = $"%{searchTerm}%";
        return await connection.QueryAsync<User>(sql, new { 
            CustomerRole = (int)UserRole.Customer, 
            SearchTerm = term 
        });
    }

    public async Task<int> AddAsync(User user)
    {
        using var connection = _connectionFactory.CreateConnection();
        if (user.Role == 0 && string.IsNullOrEmpty(user.PasswordHash))
        {
            user.Role = UserRole.Customer;
        }

        const string sql = @"
            INSERT INTO Users (FullName, Phone, Role, PasswordHash, IsActive, CreatedAt)
            VALUES (@FullName, @Phone, @Role, @PasswordHash, @IsActive, @CreatedAt);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            user.FullName,
            user.Phone,
            Role = (int)user.Role,
            user.PasswordHash,
            IsActive = user.IsActive ? 1 : 0,
            CreatedAt = user.CreatedAt.ToString("o")
        });
    }

    public async Task UpdateAsync(User user)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE Users 
            SET FullName = @FullName,
                Phone = @Phone,
                Role = @Role,
                PasswordHash = @PasswordHash,
                IsActive = @IsActive
            WHERE Id = @Id";

        await connection.ExecuteAsync(sql, new
        {
            user.Id,
            user.FullName,
            user.Phone,
            Role = (int)user.Role,
            user.PasswordHash,
            IsActive = user.IsActive ? 1 : 0
        });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Users WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    public async Task<int> AddTechnicalNoteAsync(TechnicalNote note)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO TechnicalNotes (CustomerId, AppointmentId, RecordDate, FormulaText, ExtraNotes, ImageRelativePath)
            VALUES (@CustomerId, @AppointmentId, @RecordDate, @FormulaText, @ExtraNotes, @ImageRelativePath);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            note.CustomerId,
            note.AppointmentId,
            RecordDate = note.RecordDate.ToString("o"),
            note.FormulaText,
            note.ExtraNotes,
            note.ImageRelativePath
        });
    }

    public async Task<IEnumerable<TechnicalNote>> GetTechnicalNotesByCustomerIdAsync(int customerId)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM TechnicalNotes WHERE CustomerId = @CustomerId ORDER BY RecordDate DESC";
        return await connection.QueryAsync<TechnicalNote>(sql, new { CustomerId = customerId });
    }

    public async Task<TechnicalNote?> GetTechnicalNoteByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM TechnicalNotes WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<TechnicalNote>(sql, new { Id = id });
    }

    public async Task DeleteTechnicalNoteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM TechnicalNotes WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }
}
