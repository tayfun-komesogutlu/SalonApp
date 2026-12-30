using FluentAssertions;
using Microsoft.Extensions.Configuration;
using SalonApp.Infrastructure.Data;
using Dapper;
using Xunit;

namespace SalonApp.Tests;

public class DbInitializerTests : IDisposable
{
    private readonly string _dbFile;

    public DbInitializerTests()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), $"salon_test_{Guid.NewGuid()}.db");
    }

    [Fact]
    public void Initialize_ShouldCreateAllTablesAndPragmas()
    {
        // Arrange
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", $"Data Source={_dbFile}"}
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var connectionFactory = new SqliteDbConnectionFactory(configuration);
        var initializer = new DbInitializer(connectionFactory);

        // Act
        initializer.Initialize();

        // Assert
        using var connection = connectionFactory.CreateConnection();
        
        var tables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%';"
        ).ToList();

        tables.Should().Contain(new[] {
            "Users", "Services", "StaffServices", "Appointments",
            "TechnicalNotes", "Products", "StockMovements", "Payments"
        });

        var journalMode = connection.ExecuteScalar<string>("PRAGMA journal_mode;");
        journalMode.Should().NotBeNull();

        var foreignKeys = connection.ExecuteScalar<int>("PRAGMA foreign_keys;");
        foreignKeys.Should().Be(1);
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
