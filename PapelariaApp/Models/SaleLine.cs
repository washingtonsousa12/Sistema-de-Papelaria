namespace PapelariaApp.Models;

public sealed record SaleLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice, int? KitId = null)
{
    public decimal Total => Quantity * UnitPrice;
}
