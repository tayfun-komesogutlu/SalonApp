namespace SalonApp.Core.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? SkuOrBarcode { get; set; }
    public decimal SalePrice { get; set; }
    public int StockQuantity { get; set; }
    public int CriticalLevel { get; set; }
    public bool IsForSale { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
