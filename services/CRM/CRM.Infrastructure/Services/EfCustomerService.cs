using BusinessAsUsual.Application.Services;
using CRM.Application.DTOs;
using CRM.Application.Services;
using CRM.Domain.Entities;
using CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Services;

public class EfCustomerService : ICustomerService
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public EfCustomerService(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Customer> Scoped => _db.Customers
        .Include(c => c.Opportunities)
        .Include(c => c.Activities)
        .Where(c => c.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<CustomerDto>> GetAllCustomersAsync()
        => (await Scoped.ToListAsync()).Select(MapToDto);

    public async Task<CustomerDto?> GetCustomerByIdAsync(string id)
    {
        var customer = await Scoped.FirstOrDefaultAsync(c => c.Id == id);
        return customer is null ? null : MapToDto(customer);
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request)
    {
        var customer = new Customer
        {
            CompanyId = _tenant.CompanyId,
            Name = request.Name,
            CompanyName = request.CompanyName,
            Email = request.Email,
            Phone = request.Phone,
            Website = request.Website,
            Industry = request.Industry,
            EmployeeCount = request.EmployeeCount,
            AnnualRevenue = request.AnnualRevenue,
            Description = request.Description,
            PrimaryContactName = request.PrimaryContactName,
            PrimaryContactEmail = request.PrimaryContactEmail,
            PrimaryContactPhone = request.PrimaryContactPhone,
            PrimaryContactTitle = request.PrimaryContactTitle,
            BillingAddressLine1 = request.BillingAddressLine1,
            BillingAddressLine2 = request.BillingAddressLine2,
            BillingCity = request.BillingCity,
            BillingState = request.BillingState,
            BillingPostalCode = request.BillingPostalCode,
            BillingCountry = request.BillingCountry,
            ShippingAddressLine1 = request.ShippingAddressLine1,
            ShippingAddressLine2 = request.ShippingAddressLine2,
            ShippingCity = request.ShippingCity,
            ShippingState = request.ShippingState,
            ShippingPostalCode = request.ShippingPostalCode,
            ShippingCountry = request.ShippingCountry,
            LinkedInProfile = request.LinkedInProfile,
            TwitterHandle = request.TwitterHandle,
            AccountManagerEmployeeId = request.AccountManagerEmployeeId,
            CustomerSegment = request.CustomerSegment,
            CustomerStatus = request.CustomerStatus ?? "Active",
            Tags = request.Tags,
            CreatedDate = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(string id, UpdateCustomerRequest request)
    {
        var customer = await Scoped.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException($"Customer {id} not found");

        customer.Name = request.Name;
        customer.CompanyName = request.CompanyName;
        customer.Email = request.Email;
        customer.Phone = request.Phone;
        customer.Website = request.Website;
        customer.Industry = request.Industry;
        customer.EmployeeCount = request.EmployeeCount;
        customer.AnnualRevenue = request.AnnualRevenue;
        customer.Description = request.Description;
        customer.PrimaryContactName = request.PrimaryContactName;
        customer.PrimaryContactEmail = request.PrimaryContactEmail;
        customer.PrimaryContactPhone = request.PrimaryContactPhone;
        customer.PrimaryContactTitle = request.PrimaryContactTitle;
        customer.BillingAddressLine1 = request.BillingAddressLine1;
        customer.BillingAddressLine2 = request.BillingAddressLine2;
        customer.BillingCity = request.BillingCity;
        customer.BillingState = request.BillingState;
        customer.BillingPostalCode = request.BillingPostalCode;
        customer.BillingCountry = request.BillingCountry;
        customer.ShippingAddressLine1 = request.ShippingAddressLine1;
        customer.ShippingAddressLine2 = request.ShippingAddressLine2;
        customer.ShippingCity = request.ShippingCity;
        customer.ShippingState = request.ShippingState;
        customer.ShippingPostalCode = request.ShippingPostalCode;
        customer.ShippingCountry = request.ShippingCountry;
        customer.LinkedInProfile = request.LinkedInProfile;
        customer.TwitterHandle = request.TwitterHandle;
        customer.AccountManagerEmployeeId = request.AccountManagerEmployeeId;
        customer.CustomerSegment = request.CustomerSegment;
        customer.CustomerStatus = request.CustomerStatus;
        customer.LifetimeValue = request.LifetimeValue;
        customer.Tags = request.Tags;

        await _db.SaveChangesAsync();
        return MapToDto(customer);
    }

    public async Task DeleteCustomerAsync(string id)
    {
        var customer = await Scoped.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is not null)
        {
            _db.Customers.Remove(customer);
            await _db.SaveChangesAsync();
        }
    }

    private static CustomerDto MapToDto(Customer customer) => new()
    {
        Id = customer.Id,
        Name = customer.Name,
        CompanyName = customer.CompanyName,
        Email = customer.Email,
        Phone = customer.Phone,
        Website = customer.Website,
        Industry = customer.Industry,
        EmployeeCount = customer.EmployeeCount,
        AnnualRevenue = customer.AnnualRevenue,
        Description = customer.Description,
        PrimaryContactName = customer.PrimaryContactName,
        PrimaryContactEmail = customer.PrimaryContactEmail,
        PrimaryContactPhone = customer.PrimaryContactPhone,
        PrimaryContactTitle = customer.PrimaryContactTitle,
        BillingAddressLine1 = customer.BillingAddressLine1,
        BillingAddressLine2 = customer.BillingAddressLine2,
        BillingCity = customer.BillingCity,
        BillingState = customer.BillingState,
        BillingPostalCode = customer.BillingPostalCode,
        BillingCountry = customer.BillingCountry,
        ShippingAddressLine1 = customer.ShippingAddressLine1,
        ShippingAddressLine2 = customer.ShippingAddressLine2,
        ShippingCity = customer.ShippingCity,
        ShippingState = customer.ShippingState,
        ShippingPostalCode = customer.ShippingPostalCode,
        ShippingCountry = customer.ShippingCountry,
        LinkedInProfile = customer.LinkedInProfile,
        TwitterHandle = customer.TwitterHandle,
        AccountManagerEmployeeId = customer.AccountManagerEmployeeId,
        CustomerSegment = customer.CustomerSegment,
        CustomerStatus = customer.CustomerStatus ?? "Active",
        CreatedDate = customer.CreatedDate,
        LastContactDate = customer.LastContactDate,
        LifetimeValue = customer.LifetimeValue,
        Tags = customer.Tags,
        OpportunityCount = customer.Opportunities?.Count ?? 0,
        ActivityCount = customer.Activities?.Count ?? 0
    };
}
