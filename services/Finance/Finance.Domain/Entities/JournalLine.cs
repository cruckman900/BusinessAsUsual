namespace Finance.Domain.Entities;

public class JournalLine
{
    public int Id { get; set; }
    public int JournalEntryId { get; set; }
    public int LineNumber { get; set; }
    public int AccountId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string Description { get; set; } = string.Empty;
}
