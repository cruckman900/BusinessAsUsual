using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

public class Account
{
    public int Id { get; set; }
    public Guid CompanyId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? ParentAccountId { get; set; }
    public decimal Balance { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
