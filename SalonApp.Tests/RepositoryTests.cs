using FluentAssertions;
using Microsoft.Extensions.Configuration;
using SalonApp.Core.Entities;
using SalonApp.Core.Enums;
using SalonApp.Infrastructure.Data;
using SalonApp.Infrastructure.Repositories;
using Xunit;
using Dapper;

namespace SalonApp.Tests;

public class RepositoryTests : IDisposable
{
    private readonly string _dbFile;
    private readonly SqliteDbConnectionFactory _connectionFactory;
    private readonly CustomerRepository _customerRepository;
    private readonly AppointmentRepository _appointmentRepository;

    public RepositoryTests()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), $"salon_repo_test_{Guid.NewGuid()}.db");
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", $"Data Source={_dbFile}"}
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _connectionFactory = new SqliteDbConnectionFactory(configuration);
        var initializer = new DbInitializer(_connectionFactory);
        initializer.Initialize();

        _customerRepository = new CustomerRepository(_connectionFactory);
        _appointmentRepository = new AppointmentRepository(_connectionFactory);
    }

    [Fact]
    public async Task CustomerRepository_ShouldAddSearchAndManageTechnicalNotes()
    {
        // Arrange
        var customer = new User
        {
            FullName = "Ayşe Yılmaz",
            Phone = "5551234567",
            Role = UserRole.Customer,
            PasswordHash = "hash"
        };

        // Act
        var customerId = await _customerRepository.AddAsync(customer);
        customerId.Should().BeGreaterThan(0);

        var fetched = await _customerRepository.GetByIdAsync(customerId);
        fetched.Should().NotBeNull();
        fetched!.FullName.Should().Be("Ayşe Yılmaz");

        var searchResults = await _customerRepository.SearchAsync("Ayşe");
        searchResults.Should().ContainSingle(c => c.Id == customerId);

        // Technical Notes
        var note = new TechnicalNote
        {
            CustomerId = customerId,
            FormulaText = "Blond 9.0 + 20vol",
            ExtraNotes = "Sensitive scalp"
        };
        var noteId = await _customerRepository.AddTechnicalNoteAsync(note);
        noteId.Should().BeGreaterThan(0);

        var notes = await _customerRepository.GetTechnicalNotesByCustomerIdAsync(customerId);
        notes.Should().ContainSingle(n => n.Id == noteId && n.FormulaText.Contains("Blond"));
    }

    [Fact]
    public async Task AppointmentRepository_ShouldHandleAppointmentsAndConflictDetection()
    {
        // Arrange: Need a customer, staff, and service first in db
        using var conn = _connectionFactory.CreateConnection();
        var customerId = (int)conn.ExecuteScalar<long>("INSERT INTO Users (FullName, Phone, Role, PasswordHash, CreatedAt) VALUES ('C', '1', 2, 'h', datetime('now')); SELECT last_insert_rowid();");
        var staffId = (int)conn.ExecuteScalar<long>("INSERT INTO Users (FullName, Phone, Role, PasswordHash, CreatedAt) VALUES ('S', '2', 1, 'h', datetime('now')); SELECT last_insert_rowid();");
        var serviceId = (int)conn.ExecuteScalar<long>("INSERT INTO Services (Name, DurationMinutes, DefaultPrice) VALUES ('Haircut', 30, 500); SELECT last_insert_rowid();");

        var start = DateTime.UtcNow.Date.AddHours(10);
        var end = start.AddMinutes(30);

        var appointment = new Appointment
        {
            CustomerId = customerId,
            StaffId = staffId,
            ServiceId = serviceId,
            StartTime = start,
            EndTime = end,
            Status = AppointmentStatus.Pending,
            Notes = "Test appointment"
        };

        // Act
        var apptId = await _appointmentRepository.AddAsync(appointment);
        apptId.Should().BeGreaterThan(0);

        // Conflict check: overlapping time for same staff should conflict
        var hasConflict = await _appointmentRepository.HasConflictAsync(staffId, start.AddMinutes(15), end.AddMinutes(15));
        hasConflict.Should().BeTrue();

        // No conflict for different staff
        var hasConflictOtherStaff = await _appointmentRepository.HasConflictAsync(staffId + 99, start, end);
        hasConflictOtherStaff.Should().BeFalse();

        // Update status
        await _appointmentRepository.UpdateStatusAsync(apptId, AppointmentStatus.Completed);
        var updated = await _appointmentRepository.GetByIdAsync(apptId);
        updated!.Status.Should().Be(AppointmentStatus.Completed);
    }

    public void Dispose()
    {
        if (File.Exists(_dbFile))
        {
            try
            {
                File.Delete(_dbFile);
            }
            catch
            {
                // ignore
            }
        }
    }
}
