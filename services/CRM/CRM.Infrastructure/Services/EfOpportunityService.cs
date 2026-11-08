using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using CRM.Application.DTOs;
using CRM.Application.Services;
using CRM.Domain.Entities;
using CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Services;

public class EfOpportunityService : IOpportunityService
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IEventBus? _eventBus;

    // IEventBus is optional so hosts that don't wire the bus (e.g. CRM.Web)
    // keep working; when present (CRM.API), won opportunities are published.
    public EfOpportunityService(CrmDbContext db, ITenantContext tenant, IEventBus? eventBus = null)
    {
        _db = db;
        _tenant = tenant;
        _eventBus = eventBus;
    }

    private IQueryable<Opportunity> Scoped => _db.Opportunities
        .Include(o => o.Activities)
        .Where(o => o.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<OpportunityDto>> GetAllOpportunitiesAsync()
        => (await Scoped.ToListAsync()).Select(MapToDto);

    public async Task<OpportunityDto?> GetOpportunityByIdAsync(string id)
    {
        var opp = await Scoped.FirstOrDefaultAsync(o => o.Id == id);
        return opp is null ? null : MapToDto(opp);
    }

    public async Task<IEnumerable<OpportunityDto>> GetOpportunitiesByCustomerAsync(string customerId)
        => (await Scoped.Where(o => o.CustomerId == customerId).ToListAsync()).Select(MapToDto);

    public async Task<OpportunityDto> CreateOpportunityAsync(CreateOpportunityRequest request)
    {
        var opp = new Opportunity
        {
            CompanyId = _tenant.CompanyId,
            Name = request.Name,
            CustomerId = request.CustomerId,
            LeadId = request.LeadId,
            Stage = request.Stage,
            Amount = request.Amount,
            Probability = request.Probability,
            ExpectedCloseDate = request.ExpectedCloseDate,
            Description = request.Description,
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            ProductCategory = request.ProductCategory,
            ProductDescription = request.ProductDescription,
            Quantity = request.Quantity,
            Tags = request.Tags,
            CreatedDate = DateTime.UtcNow
        };

        _db.Opportunities.Add(opp);
        await _db.SaveChangesAsync();
        return MapToDto(opp);
    }

    public async Task<OpportunityDto> UpdateOpportunityAsync(string id, UpdateOpportunityRequest request)
    {
        var opp = await Scoped.FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new KeyNotFoundException($"Opportunity {id} not found");

        var wasWon = opp.IsWon;

        opp.Name = request.Name;
        opp.CustomerId = request.CustomerId;
        opp.Stage = request.Stage;
        opp.Amount = request.Amount;
        opp.Probability = request.Probability;
        opp.ExpectedCloseDate = request.ExpectedCloseDate;
        opp.Description = request.Description;
        opp.AssignedToEmployeeId = request.AssignedToEmployeeId;
        opp.LostReason = request.LostReason;
        opp.CompetitorName = request.CompetitorName;
        opp.ProductCategory = request.ProductCategory;
        opp.ProductDescription = request.ProductDescription;
        opp.Quantity = request.Quantity;
        opp.Tags = request.Tags;

        if (opp.IsClosed && opp.ActualCloseDate == null)
        {
            opp.ActualCloseDate = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        // Publish an integration event on the won transition so downstream
        // modules (e.g. Finance) can react. Fire-and-forget via the bus.
        if (!wasWon && opp.IsWon && _eventBus is not null)
        {
            _ = _eventBus.PublishAsync(new OpportunityWonIntegrationEvent
            {
                OpportunityId = opp.Id,
                OpportunityName = opp.Name,
                CustomerId = opp.CustomerId,
                CustomerName = opp.CustomerId ?? opp.Name,
                Amount = opp.Amount,
                ProductCategory = opp.ProductCategory,
                ProductDescription = opp.ProductDescription,
                Quantity = opp.Quantity,
                AssignedToEmployeeId = opp.AssignedToEmployeeId
            });
        }

        return MapToDto(opp);
    }

    public async Task DeleteOpportunityAsync(string id)
    {
        var opp = await Scoped.FirstOrDefaultAsync(o => o.Id == id);
        if (opp is not null)
        {
            _db.Opportunities.Remove(opp);
            await _db.SaveChangesAsync();
        }
    }

    private static OpportunityDto MapToDto(Opportunity opp) => new()
    {
        Id = opp.Id,
        Name = opp.Name,
        CustomerId = opp.CustomerId,
        LeadId = opp.LeadId,
        Stage = opp.Stage.ToString(),
        Amount = opp.Amount,
        Probability = opp.Probability,
        ExpectedCloseDate = opp.ExpectedCloseDate,
        ActualCloseDate = opp.ActualCloseDate,
        Description = opp.Description,
        AssignedToEmployeeId = opp.AssignedToEmployeeId,
        IsWon = opp.IsWon,
        IsLost = opp.IsLost,
        LostReason = opp.LostReason,
        CompetitorName = opp.CompetitorName,
        ProductCategory = opp.ProductCategory,
        ProductDescription = opp.ProductDescription,
        Quantity = opp.Quantity,
        CreatedDate = opp.CreatedDate,
        LastActivityDate = opp.LastActivityDate,
        DaysInStage = opp.DaysInStage,
        Tags = opp.Tags,
        ActivityCount = opp.Activities?.Count ?? 0
    };
}
