namespace Finance.Domain.Entities;

public class BankAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AccountType { get; set; } = "Checking";
    public string Currency { get; set; } = "USD";
    public decimal CurrentBalance { get; set; }
    public decimal AvailableBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? LastReconciledDate { get; set; }
}
