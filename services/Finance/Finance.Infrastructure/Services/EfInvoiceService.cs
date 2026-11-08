using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfInvoiceService : IInvoiceService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfInvoiceService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Invoice> Scoped => _db.Invoices
        .Include(i => i.LineItems)
        .Include(i => i.Payments)
        .Where(i => i.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<InvoiceDto>> GetAllInvoicesAsync()
        => (await Scoped.ToListAsync()).Select(i => i.ToDto());

    public async Task<InvoiceDto?> GetInvoiceByIdAsync(string id)
        => (await Scoped.FirstOrDefaultAsync(i => i.Id == id))?.ToDto();

    public async Task<IEnumerable<InvoiceDto>> GetInvoicesByCustomerAsync(string customerId)
        => (await Scoped.Where(i => i.CustomerId == customerId).ToListAsync()).Select(i => i.ToDto());

    public async Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request)
    {
        var invoice = new Invoice
        {
            CompanyId = _tenant.CompanyId,
            InvoiceNumber = await NextInvoiceNumberAsync(),
            CustomerId = request.CustomerId,
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            Currency = request.Currency,
            Status = InvoiceStatus.Draft,
            DueDate = request.DueDate,
            Notes = request.Notes,
            Terms = request.Terms,
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            SourceModule = request.SourceModule,
            SourceReferenceId = request.SourceReferenceId,
            Tags = request.Tags
        };
        invoice.LineItems = request.LineItems.Select(li => li.ToEntity(invoice.Id)).ToList();

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        return invoice.ToDto();
    }

    public async Task<InvoiceDto> UpdateInvoiceAsync(string id, UpdateInvoiceRequest request)
    {
        var invoice = await Scoped.FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Invoice '{id}' not found.");

        invoice.CustomerId = request.CustomerId;
        invoice.CustomerName = request.CustomerName;
        invoice.CustomerEmail = request.CustomerEmail;
        invoice.Status = request.Status;
        invoice.Currency = request.Currency;
        invoice.DueDate = request.DueDate;
        invoice.Notes = request.Notes;
        invoice.Terms = request.Terms;
        invoice.AssignedToEmployeeId = request.AssignedToEmployeeId;
        invoice.Tags = request.Tags;

        _db.InvoiceLineItems.RemoveRange(invoice.LineItems);
        invoice.LineItems = request.LineItems.Select(li => li.ToEntity(invoice.Id)).ToList();
        invoice.LastModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return invoice.ToDto();
    }

    public async Task<InvoiceDto> SendInvoiceAsync(string id)
    {
        var invoice = await Scoped.FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Invoice '{id}' not found.");
        invoice.Status = InvoiceStatus.Sent;
        invoice.SentDate = DateTime.UtcNow;
        invoice.LastModifiedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return invoice.ToDto();
    }

    public async Task DeleteInvoiceAsync(string id)
    {
        var invoice = await Scoped.FirstOrDefaultAsync(i => i.Id == id);
        if (invoice is not null)
        {
            _db.Invoices.Remove(invoice);
            await _db.SaveChangesAsync();
        }
    }

    private async Task<string> NextInvoiceNumberAsync()
    {
        var count = await _db.Invoices.CountAsync(i => i.CompanyId == _tenant.CompanyId);
        return $"INV-{1000 + count + 1}";
    }
}
