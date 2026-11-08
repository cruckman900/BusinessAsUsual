using BusinessAsUsual.Application.Services;
using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Domain.Entities;
using CRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Services;

public class EfActivityService : IActivityService
{
    private readonly CrmDbContext _db;
    private readonly ITenantContext _tenant;

    public EfActivityService(CrmDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Activity> Scoped => _db.Activities
        .Where(a => a.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<ActivityDto>> GetAllActivitiesAsync()
        => (await Scoped.ToListAsync()).Select(MapToDto);

    public async Task<ActivityDto?> GetActivityByIdAsync(string id)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id);
        return activity is null ? null : MapToDto(activity);
    }

    public async Task<IEnumerable<ActivityDto>> GetActivitiesByLeadIdAsync(string leadId)
        => (await Scoped.Where(a => a.LeadId == leadId).ToListAsync()).Select(MapToDto);

    public async Task<IEnumerable<ActivityDto>> GetActivitiesByOpportunityIdAsync(string opportunityId)
        => (await Scoped.Where(a => a.OpportunityId == opportunityId).ToListAsync()).Select(MapToDto);

    public async Task<IEnumerable<ActivityDto>> GetActivitiesByCustomerIdAsync(string customerId)
        => (await Scoped.Where(a => a.CustomerId == customerId).ToListAsync()).Select(MapToDto);

    public async Task<IEnumerable<ActivityDto>> GetUpcomingActivitiesAsync(int days = 7)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(days);
        var activities = await Scoped
            .Where(a => !a.IsCompleted && a.DueDate.HasValue && a.DueDate.Value <= cutoffDate)
            .OrderBy(a => a.DueDate)
            .ToListAsync();
        return activities.Select(MapToDto);
    }

    public async Task<IEnumerable<ActivityDto>> GetOverdueActivitiesAsync()
    {
        var now = DateTime.UtcNow;
        var activities = await Scoped
            .Where(a => !a.IsCompleted && a.DueDate.HasValue && a.DueDate.Value < now)
            .OrderBy(a => a.DueDate)
            .ToListAsync();
        return activities.Select(MapToDto);
    }

    public async Task<ActivityDto> CreateActivityAsync(CreateActivityRequest request)
    {
        var activity = new Activity
        {
            CompanyId = _tenant.CompanyId,
            Type = request.Type,
            Subject = request.Subject,
            Description = request.Description,
            ActivityDate = request.ActivityDate,
            DueDate = request.DueDate,
            Priority = request.Priority,
            DurationMinutes = request.DurationMinutes,
            LeadId = request.LeadId,
            OpportunityId = request.OpportunityId,
            CustomerId = request.CustomerId,
            AssignedToEmployeeId = request.AssignedToEmployeeId,
            CreatedDate = DateTime.UtcNow
        };

        _db.Activities.Add(activity);
        await _db.SaveChangesAsync();
        return MapToDto(activity);
    }

    public async Task<ActivityDto> UpdateActivityAsync(string id, UpdateActivityRequest request)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new InvalidOperationException($"Activity with ID {id} not found");

        activity.Type = request.Type;
        activity.Subject = request.Subject;
        activity.Description = request.Description;
        activity.ActivityDate = request.ActivityDate;
        activity.DueDate = request.DueDate;
        activity.IsCompleted = request.IsCompleted;
        activity.CompletedDate = request.CompletedDate;
        activity.Priority = request.Priority;
        activity.DurationMinutes = request.DurationMinutes;
        activity.AssignedToEmployeeId = request.AssignedToEmployeeId;
        activity.Outcome = request.Outcome;
        activity.NextSteps = request.NextSteps;

        await _db.SaveChangesAsync();
        return MapToDto(activity);
    }

    public async Task DeleteActivityAsync(string id)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id);
        if (activity is not null)
        {
            _db.Activities.Remove(activity);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<ActivityDto> CompleteActivityAsync(string id, string? outcome = null, string? nextSteps = null)
    {
        var activity = await Scoped.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new InvalidOperationException($"Activity with ID {id} not found");

        activity.IsCompleted = true;
        activity.CompletedDate = DateTime.UtcNow;
        if (outcome != null) activity.Outcome = outcome;
        if (nextSteps != null) activity.NextSteps = nextSteps;

        await _db.SaveChangesAsync();
        return MapToDto(activity);
    }

    private static ActivityDto MapToDto(Activity activity) => new()
    {
        Id = activity.Id,
        Type = activity.Type.ToString(),
        Subject = activity.Subject,
        Description = activity.Description,
        ActivityDate = activity.ActivityDate,
        DueDate = activity.DueDate,
        IsCompleted = activity.IsCompleted,
        CompletedDate = activity.CompletedDate,
        Priority = activity.Priority.ToString(),
        DurationMinutes = activity.DurationMinutes,
        LeadId = activity.LeadId,
        OpportunityId = activity.OpportunityId,
        CustomerId = activity.CustomerId,
        AssignedToEmployeeId = activity.AssignedToEmployeeId,
        AssignedToEmployeeName = activity.AssignedToEmployeeId != null ? $"Employee {activity.AssignedToEmployeeId}" : null,
        Outcome = activity.Outcome,
        NextSteps = activity.NextSteps,
        CreatedDate = activity.CreatedDate
    };
}
