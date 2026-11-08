using CRM.Application.DTOs;
using CRM.Application.Services;
using CRM.Domain.Entities;
using CRM.Domain.Enums;
using CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace CRM.Infrastructure.Services;

public class EfLeadService : ILeadService
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public EfLeadService(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Lead> Scoped => _db.Leads
        .Include(l => l.Activities)
        .Where(l => l.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<LeadDto>> GetAllLeadsAsync()
        => (await Scoped.ToListAsync()).Select(MapToDto);

    public async Task<LeadDto?> GetLeadByIdAsync(string id)
    {
        var lead = await Scoped.FirstOrDefaultAsync(l => l.Id == id);
        return lead is null ? null : MapToDto(lead);
    }

    public async Task<LeadDto> CreateLeadAsync(CreateLeadRequest request)
    {
        var lead = new Lead
        {
            CompanyId = _tenant.CompanyId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Phone = request.Phone,
            Company = request.Company,
            JobTitle = request.JobTitle,
            Source = request.Source,
            EstimatedValue = request.EstimatedValue,
            Description = request.Description,
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            PostalCode = request.PostalCode,
            Country = request.Country,
            LinkedInProfile = request.LinkedInProfile,
            TwitterHandle = request.TwitterHandle,
            Tags = request.Tags,
            Status = LeadStatus.New,
            CreatedDate = DateTime.UtcNow
        };

        _db.Leads.Add(lead);
        await _db.SaveChangesAsync();
        return MapToDto(lead);
    }

    public async Task<LeadDto> UpdateLeadAsync(string id, UpdateLeadRequest request)
    {
        var lead = await Scoped.FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new KeyNotFoundException($"Lead {id} not found");

        lead.FirstName = request.FirstName;
        lead.LastName = request.LastName;
        lead.Email = request.Email;
        lead.Phone = request.Phone;
        lead.Company = request.Company;
        lead.JobTitle = request.JobTitle;
        lead.Status = request.Status;
        lead.Source = request.Source;
        lead.EstimatedValue = request.EstimatedValue;
        lead.Description = request.Description;
        lead.AssignedToEmployeeId = request.AssignedToEmployeeId;
        lead.AddressLine1 = request.AddressLine1;
        lead.AddressLine2 = request.AddressLine2;
        lead.City = request.City;
        lead.State = request.State;
        lead.PostalCode = request.PostalCode;
        lead.Country = request.Country;
        lead.LinkedInProfile = request.LinkedInProfile;
        lead.TwitterHandle = request.TwitterHandle;
        lead.Tags = request.Tags;

        await _db.SaveChangesAsync();
        return MapToDto(lead);
    }

    public async Task DeleteLeadAsync(string id)
    {
        var lead = await Scoped.FirstOrDefaultAsync(l => l.Id == id);
        if (lead is not null)
        {
            _db.Leads.Remove(lead);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<LeadDto> ConvertLeadToCustomerAsync(string id)
    {
        var lead = await Scoped.FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new KeyNotFoundException($"Lead {id} not found");

        lead.Status = LeadStatus.Converted;
        lead.ConvertedDate = DateTime.UtcNow;
        lead.ConvertedToCustomerId = Guid.NewGuid().ToString();

        await _db.SaveChangesAsync();
        return MapToDto(lead);
    }

    private static LeadDto MapToDto(Lead lead) => new()
    {
        Id = lead.Id,
        FirstName = lead.FirstName,
        LastName = lead.LastName,
        FullName = lead.FullName,
        Email = lead.Email,
        Phone = lead.Phone,
        Company = lead.Company,
        JobTitle = lead.JobTitle,
        Status = lead.Status.ToString(),
        Source = lead.Source.ToString(),
        EstimatedValue = lead.EstimatedValue,
        Description = lead.Description,
        AssignedToEmployeeId = lead.AssignedToEmployeeId,
        AddressLine1 = lead.AddressLine1,
        AddressLine2 = lead.AddressLine2,
        City = lead.City,
        State = lead.State,
        PostalCode = lead.PostalCode,
        Country = lead.Country,
        LinkedInProfile = lead.LinkedInProfile,
        TwitterHandle = lead.TwitterHandle,
        CreatedDate = lead.CreatedDate,
        LastContactedDate = lead.LastContactedDate,
        QualifiedDate = lead.QualifiedDate,
        ConvertedDate = lead.ConvertedDate,
        ConvertedToCustomerId = lead.ConvertedToCustomerId,
        Tags = lead.Tags,
        ActivityCount = lead.Activities?.Count ?? 0
    };
}
