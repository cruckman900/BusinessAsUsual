using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfBillService : IBillService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfBillService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Bill> Scoped => _db.Bills.Include(b => b.LineItems).Where(b => b.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<BillDto>> GetAllBillsAsync()
        => (await Scoped.ToListAsync()).Select(ToDto);

    public async Task<BillDto?> GetBillByIdAsync(string id)
        => (await Scoped.FirstOrDefaultAsync(b => b.Id == id)) is { } bill ? ToDto(bill) : null;

    public async Task<IEnumerable<BillDto>> GetBillsByVendorAsync(string vendorId)
        => (await Scoped.Where(b => b.VendorId == vendorId).ToListAsync()).Select(ToDto);

    public async Task<BillDto> CreateBillAsync(CreateBillRequest request)
    {
        var count = await _db.Bills.CountAsync(b => b.CompanyId == _tenant.CompanyId);
        var bill = new Bill
        {
            CompanyId = _tenant.CompanyId,
            BillNumber = $"BILL-{count + 1:D3}",
            VendorId = request.VendorId,
            VendorName = request.VendorName,
            VendorEmail = request.VendorEmail,
            Status = BillStatus.Draft,
            Currency = request.Currency,
            BillDate = DateTime.UtcNow,
            DueDate = request.DueDate,
            Notes = request.Notes,
            Terms = request.Terms,
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            Tags = request.Tags,
            CreatedDate = DateTime.UtcNow
        };
        bill.LineItems = request.LineItems.Select(li => new BillLineItem
        {
            BillId = bill.Id,
            Description = li.Description,
            Quantity = li.Quantity,
            UnitPrice = li.UnitPrice,
            TaxPercent = li.TaxPercent,
            ExpenseCategory = li.ExpenseCategory
        }).ToList();

        _db.Bills.Add(bill);
        await _db.SaveChangesAsync();
        return ToDto(bill);
    }

    public async Task<BillDto> UpdateBillAsync(string id, UpdateBillRequest request)
    {
        var bill = await Scoped.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new KeyNotFoundException($"Bill {id} not found");

        bill.VendorId = request.VendorId;
        bill.VendorName = request.VendorName;
        bill.VendorEmail = request.VendorEmail;
        bill.Status = request.Status;
        bill.Currency = request.Currency;
        bill.DueDate = request.DueDate;
        bill.Notes = request.Notes;
        bill.Terms = request.Terms;
        bill.AssignedToEmployeeId = request.AssignedToEmployeeId;
        bill.Tags = request.Tags;

        _db.BillLineItems.RemoveRange(bill.LineItems);
        bill.LineItems = request.LineItems.Select(li => new BillLineItem
        {
            BillId = bill.Id,
            Description = li.Description,
            Quantity = li.Quantity,
            UnitPrice = li.UnitPrice,
            TaxPercent = li.TaxPercent,
            ExpenseCategory = li.ExpenseCategory
        }).ToList();

        if (request.Status == BillStatus.Paid && bill.PaidDate == null)
        {
            bill.PaidDate = DateTime.UtcNow;
            bill.AmountPaid = bill.Total;
        }

        await _db.SaveChangesAsync();
        return ToDto(bill);
    }

    public async Task DeleteBillAsync(string id)
    {
        var bill = await Scoped.FirstOrDefaultAsync(b => b.Id == id);
        if (bill is not null)
        {
            _db.Bills.Remove(bill);
            await _db.SaveChangesAsync();
        }
    }

    private static BillDto ToDto(Bill bill) => new()
    {
        Id = bill.Id,
        BillNumber = bill.BillNumber,
        VendorId = bill.VendorId,
        VendorName = bill.VendorName,
        VendorEmail = bill.VendorEmail,
        Status = bill.Status.ToString(),
        Currency = bill.Currency.ToString(),
        BillDate = bill.BillDate,
        DueDate = bill.DueDate,
        PaidDate = bill.PaidDate,
        Notes = bill.Notes,
        Terms = bill.Terms,
        AssignedToEmployeeId = bill.AssignedToEmployeeId,
        LineItems = bill.LineItems.Select(li => new BillLineItemDto
        {
            Id = li.Id,
            Description = li.Description,
            Quantity = li.Quantity,
            UnitPrice = li.UnitPrice,
            TaxPercent = li.TaxPercent,
            LineTotal = li.LineTotal,
            ExpenseCategory = li.ExpenseCategory
        }).ToList(),
        Subtotal = bill.Subtotal,
        TotalTax = bill.TotalTax,
        Total = bill.Total,
        AmountPaid = bill.AmountPaid,
        BalanceDue = bill.BalanceDue,
        IsPaid = bill.IsPaid,
        IsOverdue = bill.IsOverdue,
        CreatedDate = bill.CreatedDate,
        Tags = bill.Tags
    };
}
