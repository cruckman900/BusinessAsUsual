namespace Finance.Domain.Entities;

public class BillLineItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string BillId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal TaxPercent { get; set; }
    public string? ExpenseCategory { get; set; }

    public decimal LineSubtotal => Quantity * UnitPrice;
    public decimal LineTax => LineSubtotal * (TaxPercent / 100m);
    public decimal LineTotal => LineSubtotal + LineTax;
}
