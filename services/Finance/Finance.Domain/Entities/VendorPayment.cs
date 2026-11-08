using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

public class VendorPayment
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string? BillId { get; set; }
    public string? VendorId { get; set; }
    public string? VendorName { get; set; }

    public decimal Amount { get; set; }
    public Currency Currency { get; set; } = Currency.USD;
    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;

    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
