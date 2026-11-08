using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfPaymentService : IPaymentService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfPaymentService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Payment> Scoped => _db.Payments.Where(p => p.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<PaymentDto>> GetAllPaymentsAsync()
    {
        var payments = await Scoped.ToListAsync();
        var result = new List<PaymentDto>();
        foreach (var p in payments) result.Add(p.ToDto(await InvoiceNumberForAsync(p.InvoiceId)));
        return result;
    }

    public async Task<PaymentDto?> GetPaymentByIdAsync(string id)
    {
        var p = await Scoped.FirstOrDefaultAsync(x => x.Id == id);
        return p is null ? null : p.ToDto(await InvoiceNumberForAsync(p.InvoiceId));
    }

    public async Task<IEnumerable<PaymentDto>> GetPaymentsByInvoiceAsync(string invoiceId)
    {
        var payments = await Scoped.Where(p => p.InvoiceId == invoiceId).ToListAsync();
        var invoiceNumber = await InvoiceNumberForAsync(invoiceId);
        return payments.Select(p => p.ToDto(invoiceNumber));
    }

    public async Task<PaymentDto> RecordPaymentAsync(RecordPaymentRequest request)
    {
        var payment = new Payment
        {
            CompanyId = _tenant.CompanyId,
            InvoiceId = request.InvoiceId,
            CustomerId = request.CustomerId,
            Amount = request.Amount,
            Currency = request.Currency,
            Method = request.Method,
            Status = request.Status,
            PaymentDate = request.PaymentDate ?? DateTime.UtcNow,
            ProcessedDate = request.Status == PaymentStatus.Completed ? DateTime.UtcNow : null,
            TransactionReference = request.TransactionReference,
            Notes = request.Notes
        };
        _db.Payments.Add(payment);

        var invoice = await _db.Invoices.Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == request.InvoiceId && i.CompanyId == _tenant.CompanyId);
        if (invoice is not null)
        {
            invoice.Payments.Add(payment);
            if (invoice.IsPaid)
            {
                invoice.Status = InvoiceStatus.Paid;
                invoice.PaidDate = DateTime.UtcNow;
            }
            else if (invoice.AmountPaid > 0)
            {
                invoice.Status = InvoiceStatus.PartiallyPaid;
            }
            invoice.LastModifiedDate = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return payment.ToDto(invoice?.InvoiceNumber);
    }

    public async Task DeletePaymentAsync(string id)
    {
        var payment = await Scoped.FirstOrDefaultAsync(p => p.Id == id);
        if (payment is not null)
        {
            _db.Payments.Remove(payment);
            await _db.SaveChangesAsync();
        }
    }

    private async Task<string?> InvoiceNumberForAsync(string? invoiceId)
        => invoiceId is null ? null : (await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId))?.InvoiceNumber;
}
