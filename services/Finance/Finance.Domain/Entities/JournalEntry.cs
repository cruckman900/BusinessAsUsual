using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

public class JournalEntry
{
    public int Id { get; set; }
    public Guid CompanyId { get; set; }
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public JournalEntrySource Source { get; set; }
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;

    public List<JournalLine> Lines { get; set; } = new();

    public decimal TotalDebits => Lines.Sum(l => l.DebitAmount);
    public decimal TotalCredits => Lines.Sum(l => l.CreditAmount);

    public string CreatedBy { get; set; } = "System";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? PostedDate { get; set; }
}
