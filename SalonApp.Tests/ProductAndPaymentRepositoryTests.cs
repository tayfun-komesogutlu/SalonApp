using FluentAssertions;
using Microsoft.Extensions.Configuration;
using SalonApp.Core.Entities;
using SalonApp.Core.Enums;
using SalonApp.Infrastructure.Data;
using SalonApp.Infrastructure.Repositories;
using Xunit;

namespace SalonApp.Tests;

public class ProductAndPaymentRepositoryTests : IDisposable
{
    private readonly string _dbFile;
    private readonly SqliteDbConnectionFactory _connectionFactory;
    private readonly ProductRepository _productRepository;
    private readonly PaymentRepository _paymentRepository;

    public ProductAndPaymentRepositoryTests()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), $"salon_prod_pay_test_{Guid.NewGuid()}.db");
        var inMemorySettings = new Dictionary<string, string?> {
            {"ConnectionStrings:DefaultConnection", $"Data Source={_dbFile}"}
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _connectionFactory = new SqliteDbConnectionFactory(configuration);
        var initializer = new DbInitializer(_connectionFactory);
        initializer.Initialize();

        _productRepository = new ProductRepository(_connectionFactory);
        _paymentRepository = new PaymentRepository(_connectionFactory);
    }

    [Fact]
    public async Task ProductRepository_ShouldManageStockMovementsAndUpdateQuantity()
    {
        // Arrange
        var product = new Product
        {
            Name = "Shampoo",
            SkuOrBarcode = "SH123",
            SalePrice = 250m,
            StockQuantity = 10,
            CriticalLevel = 5,
            IsForSale = true,
            IsActive = true
        };

        var productId = await _productRepository.AddAsync(product);
        productId.Should().BeGreaterThan(0);

        // Low stock check initially should be empty (10 > 5)
        var lowStockBefore = await _productRepository.GetLowStockAsync();
        lowStockBefore.Should().BeEmpty();

        // Act: Add stock movement (sale of 6 items -> quantity change -6)
        var movement = new StockMovement
        {
            ProductId = productId,
            QuantityChange = -6,
            MovementType = StockMovementType.Sale,
            Note = "Sold to customer"
        };

        await _productRepository.AddStockMovementAsync(movement);

        // Assert: Stock quantity should now be 4 (10 - 6), which is <= critical level 5
        var updatedProduct = await _productRepository.GetByIdAsync(productId);
        updatedProduct!.StockQuantity.Should().Be(4);

        var lowStockAfter = await _productRepository.GetLowStockAsync();
        lowStockAfter.Should().ContainSingle(p => p.Id == productId);

        var movements = await _productRepository.GetStockMovementsByProductIdAsync(productId);
        movements.Should().ContainSingle(m => m.QuantityChange == -6);
    }

    [Fact]
    public async Task PaymentRepository_ShouldEnsureAmountsConsistencyAndCalculateRevenue()
    {
        // Arrange
        var payment1 = new Payment
        {
            OriginalAmount = 1000m,
            DiscountAmount = 200m,
            PaymentMethod = PaymentMethod.Cash,
            PaidAt = DateTime.UtcNow
        };

        var payment2 = new Payment
        {
            OriginalAmount = 500m,
            DiscountAmount = 0m,
            PaymentMethod = PaymentMethod.Card,
            PaidAt = DateTime.UtcNow
        };

        // Act
        var id1 = await _paymentRepository.AddAsync(payment1);
        var id2 = await _paymentRepository.AddAsync(payment2);

        id1.Should().BeGreaterThan(0);
        id2.Should().BeGreaterThan(0);

        var fetched1 = await _paymentRepository.GetByIdAsync(id1);
        fetched1!.FinalAmount.Should().Be(800m); // 1000 - 200

        var fetched2 = await _paymentRepository.GetByIdAsync(id2);
        fetched2!.FinalAmount.Should().Be(500m);

        var allPayments = await _paymentRepository.GetAllAsync();
        allPayments.Should().HaveCount(2);

        var revenue = await _paymentRepository.GetTotalRevenueByDateRangeAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        revenue.Should().Be(1300m); // 800 + 500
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
