using System.Data;
using Dapper;
using SalonApp.Core.Entities;
using SalonApp.Core.Enums;
using SalonApp.Core.Interfaces;

namespace SalonApp.Infrastructure.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AppointmentRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Appointments WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<Appointment>(sql, new { Id = id });
    }

    public async Task<IEnumerable<Appointment>> GetAllAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT * FROM Appointments ORDER BY StartTime DESC";
        return await connection.QueryAsync<Appointment>(sql);
    }

    public async Task<IEnumerable<Appointment>> GetByDateRangeAndStaffAsync(DateTime startDate, DateTime endDate, int? staffId = null)
    {
        using var connection = _connectionFactory.CreateConnection();
        var sql = "SELECT * FROM Appointments WHERE StartTime >= @StartDate AND StartTime <= @EndDate";
        if (staffId.HasValue)
        {
            sql += " AND StaffId = @StaffId";
        }
        sql += " ORDER BY StartTime ASC";

        return await connection.QueryAsync<Appointment>(sql, new { 
            StartDate = startDate.ToString("o"), 
            EndDate = endDate.ToString("o"), 
            StaffId = staffId 
        });
    }

    public async Task<int> AddAsync(Appointment appointment)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO Appointments (CustomerId, StaffId, ServiceId, StartTime, EndTime, Status, Notes, CreatedAt)
            VALUES (@CustomerId, @StaffId, @ServiceId, @StartTime, @EndTime, @Status, @Notes, @CreatedAt);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            appointment.CustomerId,
            appointment.StaffId,
            appointment.ServiceId,
            StartTime = appointment.StartTime.ToString("o"),
            EndTime = appointment.EndTime.ToString("o"),
            Status = (int)appointment.Status,
            appointment.Notes,
            CreatedAt = appointment.CreatedAt.ToString("o")
        });
    }

    public async Task UpdateAsync(Appointment appointment)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE Appointments 
            SET CustomerId = @CustomerId,
                StaffId = @StaffId,
                ServiceId = @ServiceId,
                StartTime = @StartTime,
                EndTime = @EndTime,
                Status = @Status,
                Notes = @Notes
            WHERE Id = @Id";

        await connection.ExecuteAsync(sql, new
        {
            appointment.Id,
            appointment.CustomerId,
            appointment.StaffId,
            appointment.ServiceId,
            StartTime = appointment.StartTime.ToString("o"),
            EndTime = appointment.EndTime.ToString("o"),
            Status = (int)appointment.Status,
            appointment.Notes
        });
    }

    public async Task UpdateStatusAsync(int id, AppointmentStatus status)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "UPDATE Appointments SET Status = @Status WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id, Status = (int)status });
    }

    public async Task DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Appointments WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    public async Task<bool> HasConflictAsync(int staffId, DateTime startTime, DateTime endTime, int? excludeAppointmentId = null)
    {
        using var connection = _connectionFactory.CreateConnection();
        var sql = @"
            SELECT COUNT(1) FROM Appointments 
            WHERE StaffId = @StaffId 
              AND Status NOT IN (@CancelledStatus, @NoShowStatus)
              AND StartTime < @EndTime 
              AND EndTime > @StartTime";

        var parameters = new DynamicParameters();
        parameters.Add("StaffId", staffId);
        parameters.Add("CancelledStatus", (int)AppointmentStatus.Cancelled);
        parameters.Add("NoShowStatus", (int)AppointmentStatus.NoShow);
        parameters.Add("StartTime", startTime.ToString("o"));
        parameters.Add("EndTime", endTime.ToString("o"));

        if (excludeAppointmentId.HasValue)
        {
            sql += " AND Id != @ExcludeId";
            parameters.Add("ExcludeId", excludeAppointmentId.Value);
        }

        var count = await connection.ExecuteScalarAsync<int>(sql, parameters);
        return count > 0;
    }
}
