using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfVendorPaymentService : IVendorPaymentService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfVendorPaymentService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<VendorPayment> Scoped => _db.VendorPayments.Where(p => p.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<VendorPaymentDto>> GetAllVendorPaymentsAsync()
        => (await Scoped.ToListAsync()).Select(ToDto);

    public async Task<VendorPaymentDto?> GetVendorPaymentByIdAsync(string id)
        => (await Scoped.FirstOrDefaultAsync(p => p.Id == id)) is { } p ? ToDto(p) : null;

    public async Task<IEnumerable<VendorPaymentDto>> GetVendorPaymentsByBillAsync(string billId)
        => (await Scoped.Where(p => p.BillId == billId).ToListAsync()).Select(ToDto);

    public async Task<VendorPaymentDto> RecordVendorPaymentAsync(RecordVendorPaymentRequest request)
    {
        var payment = new VendorPayment
        {
            CompanyId = _tenant.CompanyId,
            BillId = request.BillId,
            VendorId = request.VendorId,
            Amount = request.Amount,
            Currency = request.Currency,
            Method = request.Method,
            Status = request.Status,
            PaymentDate = request.PaymentDate ?? DateTime.UtcNow,
            TransactionReference = request.TransactionReference,
            Notes = request.Notes,
            CreatedDate = DateTime.UtcNow
        };

        if (request.BillId is not null)
        {
            var bill = await _db.Bills.FirstOrDefaultAsync(b => b.Id == request.BillId && b.CompanyId == _tenant.CompanyId);
            if (bill is not null)
            {
                payment.VendorName = bill.VendorName;
                bill.AmountPaid += request.Amount;
            }
        }

        _db.VendorPayments.Add(payment);
        await _db.SaveChangesAsync();
        return ToDto(payment);
    }

    public async Task DeleteVendorPaymentAsync(string id)
    {
        var payment = await Scoped.FirstOrDefaultAsync(p => p.Id == id);
        if (payment is not null)
        {
            _db.VendorPayments.Remove(payment);
            await _db.SaveChangesAsync();
        }
    }

    private static VendorPaymentDto ToDto(VendorPayment p) => new()
    {
        Id = p.Id,
        BillId = p.BillId,
        VendorId = p.VendorId,
        VendorName = p.VendorName,
        Amount = p.Amount,
        Currency = p.Currency.ToString(),
        Method = p.Method.ToString(),
        Status = p.Status.ToString(),
        PaymentDate = p.PaymentDate,
        TransactionReference = p.TransactionReference,
        Notes = p.Notes,
        CreatedDate = p.CreatedDate
    };
}
