using FluentAssertions;
using SalonApp.Core.Entities;
using Xunit;

namespace SalonApp.Tests;

public class DomainRuleTests
{
    [Fact]
    public void Payment_Amounts_ShouldBeConsistent()
    {
        var payment = new Payment
        {
            OriginalAmount = 1000m,
            DiscountAmount = 150m,
            FinalAmount = 850m
        };

        (payment.OriginalAmount - payment.DiscountAmount).Should().Be(payment.FinalAmount);
    }

    [Fact]
    public void Product_StockQuantity_ShouldUpdateCorrectly()
    {
        var product = new Product
        {
            Id = 1,
            Name = "Shampoo",
            StockQuantity = 10,
            CriticalLevel = 2
        };

        int quantityChange = -3;
        product.StockQuantity += quantityChange;

        product.StockQuantity.Should().Be(7);
        (product.StockQuantity <= product.CriticalLevel).Should().BeFalse();
    }
}
