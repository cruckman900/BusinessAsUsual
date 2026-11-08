using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

public class Bill
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string BillNumber { get; set; } = string.Empty;

    public string? VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string? VendorEmail { get; set; }

    public BillStatus Status { get; set; } = BillStatus.Draft;
    public Currency Currency { get; set; } = Currency.USD;

    public DateTime BillDate { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? PaidDate { get; set; }

    public string? Notes { get; set; }
    public string? Terms { get; set; }
    public string? AssignedToEmployeeId { get; set; }

    public List<BillLineItem> LineItems { get; set; } = new();

    public decimal Subtotal => LineItems.Sum(li => li.LineSubtotal);
    public decimal TotalTax => LineItems.Sum(li => li.LineTax);
    public decimal Total => LineItems.Sum(li => li.LineTotal);
    public decimal AmountPaid { get; set; }
    public decimal BalanceDue => Total - AmountPaid;
    public bool IsPaid => Status == BillStatus.Paid;
    public bool IsOverdue => !IsPaid && DueDate.HasValue && DueDate.Value.Date < DateTime.UtcNow.Date && Status != BillStatus.Cancelled;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public List<string>? Tags { get; set; }
}
