using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfCollectionService : ICollectionService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IInvoiceService _invoiceService;

    public EfCollectionService(FinanceDbContext db, ITenantContext tenant, IInvoiceService invoiceService)
    {
        _db = db;
        _tenant = tenant;
        _invoiceService = invoiceService;
    }

    private IQueryable<CollectionActivity> Scoped => _db.CollectionActivities.Where(a => a.CompanyId == _tenant.CompanyId);

    public async Task<AgingReportDto> GenerateAgingReportAsync(DateTime? asOfDate = null)
    {
        var reportDate = asOfDate ?? DateTime.UtcNow;
        var invoices = await _invoiceService.GetAllInvoicesAsync();

        var customerGroups = invoices
            .Where(inv => inv.BalanceDue > 0)
            .GroupBy(inv => new { inv.CustomerId, inv.CustomerName });

        var buckets = new List<AgingBucketDto>();

        foreach (var group in customerGroups)
        {
            var bucket = new AgingBucketDto
            {
                CustomerId = group.Key.CustomerId ?? "",
                CustomerName = group.Key.CustomerName
            };

            foreach (var invoice in group)
            {
                if (!invoice.DueDate.HasValue) continue;

                var daysOverdue = (reportDate - invoice.DueDate.Value).Days;
                var balance = invoice.BalanceDue;

                if (daysOverdue < 0)
                    bucket.Current += balance;
                else if (daysOverdue <= 30)
                    bucket.Days30 += balance;
                else if (daysOverdue <= 60)
                    bucket.Days60 += balance;
                else if (daysOverdue <= 90)
                    bucket.Days90 += balance;
                else
                    bucket.Days120Plus += balance;

                bucket.TotalOverdue += balance;
                bucket.OverdueInvoiceCount++;

                if (bucket.OldestInvoiceDate == null || invoice.IssueDate < bucket.OldestInvoiceDate)
                    bucket.OldestInvoiceDate = invoice.IssueDate;
            }

            buckets.Add(bucket);
        }

        var report = new AgingReportDto
        {
            ReportDate = reportDate,
            Buckets = buckets.OrderByDescending(b => b.TotalOverdue).ToList(),
            TotalCurrent = buckets.Sum(b => b.Current),
            Total30Days = buckets.Sum(b => b.Days30),
            Total60Days = buckets.Sum(b => b.Days60),
            Total90Days = buckets.Sum(b => b.Days90),
            Total120Plus = buckets.Sum(b => b.Days120Plus)
        };

        report.GrandTotal = report.TotalCurrent + report.Total30Days + report.Total60Days +
                           report.Total90Days + report.Total120Plus;

        return report;
    }

    public async Task<IEnumerable<CollectionActivityDto>> GetAllActivitiesAsync()
        => (await Scoped.OrderByDescending(a => a.ActivityDate).ToListAsync()).Select(ToDto);

    public async Task<IEnumerable<CollectionActivityDto>> GetActivitiesByInvoiceAsync(string invoiceId)
        => (await Scoped.Where(a => a.InvoiceId == invoiceId).OrderByDescending(a => a.ActivityDate).ToListAsync()).Select(ToDto);

    public async Task<IEnumerable<CollectionActivityDto>> GetActivitiesByCustomerAsync(string customerId)
        => (await Scoped.Where(a => a.CustomerId == customerId).OrderByDescending(a => a.ActivityDate).ToListAsync()).Select(ToDto);

    public async Task<CollectionActivityDto?> GetActivityByIdAsync(string id)
        => (await Scoped.FirstOrDefaultAsync(a => a.Id == id)) is { } a ? ToDto(a) : null;

    public async Task<CollectionActivityDto> CreateActivityAsync(CreateCollectionActivityRequest request)
    {
        string? invoiceNumber = null;
        string? customerId = null;
        string customerName = string.Empty;

        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == request.InvoiceId && i.CompanyId == _tenant.CompanyId);
        if (invoice is not null)
        {
            invoiceNumber = invoice.InvoiceNumber;
            customerId = invoice.CustomerId;
            customerName = invoice.CustomerName;
        }

        var activity = new CollectionActivity
        {
            CompanyId = _tenant.CompanyId,
            InvoiceId = request.InvoiceId,
            InvoiceNumber = invoiceNumber ?? string.Empty,
            CustomerId = customerId,
            CustomerName = customerName,
            ActivityType = request.ActivityType,
            ActivityDate = DateTime.UtcNow,
            ContactMethod = request.ContactMethod,
            ContactPerson = request.ContactPerson,
            Notes = request.Notes,
            Outcome = request.Outcome,
            PromisedPaymentDate = request.PromisedPaymentDate,
            PromisedAmount = request.PromisedAmount,
            Status = "Open",
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            CreatedDate = DateTime.UtcNow
        };

        _db.CollectionActivities.Add(activity);
        await _db.SaveChangesAsync();
        return ToDto(activity);
    }

    public async Task<CollectionActivityDto> UpdateActivityAsync(string id, UpdateCollectionActivityRequest request)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new KeyNotFoundException($"Collection activity {id} not found");

        activity.ActivityType = request.ActivityType;
        activity.ContactMethod = request.ContactMethod;
        activity.ContactPerson = request.ContactPerson;
        activity.Notes = request.Notes;
        activity.Outcome = request.Outcome;
        activity.PromisedPaymentDate = request.PromisedPaymentDate;
        activity.PromisedAmount = request.PromisedAmount;
        activity.Status = request.Status;

        await _db.SaveChangesAsync();
        return ToDto(activity);
    }

    public async Task DeleteActivityAsync(string id)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id);
        if (activity is not null)
        {
            _db.CollectionActivities.Remove(activity);
            await _db.SaveChangesAsync();
        }
    }

    private static CollectionActivityDto ToDto(CollectionActivity a) => new()
    {
        Id = a.Id,
        InvoiceId = a.InvoiceId,
        InvoiceNumber = a.InvoiceNumber,
        CustomerId = a.CustomerId,
        CustomerName = a.CustomerName,
        ActivityType = a.ActivityType,
        ActivityDate = a.ActivityDate,
        ContactMethod = a.ContactMethod,
        ContactPerson = a.ContactPerson,
        Notes = a.Notes,
        Outcome = a.Outcome,
        PromisedPaymentDate = a.PromisedPaymentDate,
        PromisedAmount = a.PromisedAmount,
        Status = a.Status,
        AssignedToEmployeeId = a.AssignedToEmployeeId,
        CreatedDate = a.CreatedDate
    };
}
