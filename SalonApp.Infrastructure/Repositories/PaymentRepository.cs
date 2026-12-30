using System.Data;
using Dapper;
using SalonApp.Core.Entities;
using SalonApp.Core.Interfaces;

namespace SalonApp.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public PaymentRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Payment?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Payments WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<Payment>(sql, new { Id = id });
    }

    public async Task<IEnumerable<Payment>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Payments ORDER BY PaidAt DESC";
        return await connection.QueryAsync<Payment>(sql);
    }

    public async Task<IEnumerable<Payment>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Payments WHERE PaidAt >= @StartDate AND PaidAt <= @EndDate ORDER BY PaidAt DESC";
        return await connection.QueryAsync<Payment>(sql, new { 
            StartDate = startDate.ToString("o"), 
            EndDate = endDate.ToString("o") 
        });
    }

    public async Task<int> AddAsync(Payment payment)
    {
        // Ensure consistency between Original, Discount and Final amount
        payment.FinalAmount = payment.OriginalAmount - payment.DiscountAmount;

        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO Payments (AppointmentId, OriginalAmount, DiscountAmount, FinalAmount, DiscountNote, PaymentMethod, PaidAt)
            VALUES (@AppointmentId, @OriginalAmount, @DiscountAmount, @FinalAmount, @DiscountNote, @PaymentMethod, @PaidAt);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            payment.AppointmentId,
            payment.OriginalAmount,
            payment.DiscountAmount,
            payment.FinalAmount,
            payment.DiscountNote,
            PaymentMethod = (int)payment.PaymentMethod,
            PaidAt = payment.PaidAt.ToString("o")
        });
    }

    public async Task UpdateAsync(Payment payment)
    {
        // Ensure consistency
        payment.FinalAmount = payment.OriginalAmount - payment.DiscountAmount;

        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE Payments 
            SET AppointmentId = @AppointmentId,
                OriginalAmount = @OriginalAmount,
                DiscountAmount = @DiscountAmount,
                FinalAmount = @FinalAmount,
                DiscountNote = @DiscountNote,
                PaymentMethod = @PaymentMethod,
                PaidAt = @PaidAt
            WHERE Id = @Id";

        await connection.ExecuteAsync(sql, new
        {
            payment.Id,
            payment.AppointmentId,
            payment.OriginalAmount,
            payment.DiscountAmount,
            payment.FinalAmount,
            payment.DiscountNote,
            PaymentMethod = (int)payment.PaymentMethod,
            PaidAt = payment.PaidAt.ToString("o")
        });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Payments WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    public async Task<decimal> GetTotalRevenueByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT COALESCE(SUM(FinalAmount), 0) FROM Payments WHERE PaidAt >= @StartDate AND PaidAt <= @EndDate";
        return await connection.ExecuteScalarAsync<decimal>(sql, new { 
            StartDate = startDate.ToString("o"), 
            EndDate = endDate.ToString("o") 
        });
    }
}
