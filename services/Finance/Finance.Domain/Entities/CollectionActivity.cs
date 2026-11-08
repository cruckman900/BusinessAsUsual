namespace Finance.Domain.Entities;

public class CollectionActivity
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string InvoiceId { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public string ActivityType { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; } = DateTime.UtcNow;
    public string? ContactMethod { get; set; }
    public string? ContactPerson { get; set; }
    public string? Notes { get; set; }
    public string? Outcome { get; set; }
    public DateTime? PromisedPaymentDate { get; set; }
    public decimal? PromisedAmount { get; set; }
    public string Status { get; set; } = "Open";
    public string? AssignedToEmployeeId { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
