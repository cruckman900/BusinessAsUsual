using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class MiningAuditLogRepository : IMiningAuditLogRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public MiningAuditLogRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<MiningAuditLogEntry>> GetAllAsync()
    {
        return await _context.MiningAuditLogEntries
            .Where(a => a.CompanyId == _tenantContext.CompanyId)
            .OrderByDescending(a => a.PerformedAtUtc)
            .ToListAsync();
    }

    public async Task<IEnumerable<MiningAuditLogEntry>> GetByEntityAsync(string entityType, Guid entityId)
    {
        return await _context.MiningAuditLogEntries
            .Where(a => a.CompanyId == _tenantContext.CompanyId
                && a.EntityType == entityType
                && a.EntityId == entityId)
            .OrderByDescending(a => a.PerformedAtUtc)
            .ToListAsync();
    }

    public async Task<MiningAuditLogEntry> CreateAsync(MiningAuditLogEntry entry)
    {
        entry.CompanyId = _tenantContext.CompanyId;
        _context.MiningAuditLogEntries.Add(entry);
        await _context.SaveChangesAsync();
        return entry;
    }
}
