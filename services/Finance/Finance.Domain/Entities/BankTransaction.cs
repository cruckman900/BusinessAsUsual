namespace Finance.Domain.Entities;

public class BankTransaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string BankAccountId { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal RunningBalance { get; set; }
    public string? Category { get; set; }
    public bool IsReconciled { get; set; }
    public string? MatchedToInvoiceId { get; set; }
    public string? MatchedToBillId { get; set; }
    public string? MatchedToPaymentId { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
