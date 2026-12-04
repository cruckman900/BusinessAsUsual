using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class MaintenanceWorkOrderRepository : IMaintenanceWorkOrderRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public MaintenanceWorkOrderRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<MaintenanceWorkOrder>> GetAllAsync()
    {
        return await _context.MaintenanceWorkOrders
            .Where(w => w.CompanyId == _tenantContext.CompanyId)
            .Include(w => w.Equipment)
            .Include(w => w.PartsUsed)
            .OrderByDescending(w => w.OpenedDate)
            .ToListAsync();
    }

    public async Task<MaintenanceWorkOrder?> GetByIdAsync(Guid id)
    {
        return await _context.MaintenanceWorkOrders
            .Where(w => w.CompanyId == _tenantContext.CompanyId)
            .Include(w => w.Equipment)
            .Include(w => w.PartsUsed)
            .FirstOrDefaultAsync(w => w.Id == id);
    }

    public async Task<MaintenanceWorkOrder> CreateAsync(MaintenanceWorkOrder workOrder)
    {
        workOrder.CompanyId = _tenantContext.CompanyId;
        _context.MaintenanceWorkOrders.Add(workOrder);
        await _context.SaveChangesAsync();
        return workOrder;
    }

    public async Task<MaintenanceWorkOrder> UpdateAsync(MaintenanceWorkOrder workOrder)
    {
        var exists = await _context.MaintenanceWorkOrders
            .AsNoTracking()
            .AnyAsync(w => w.Id == workOrder.Id && w.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Maintenance work order {workOrder.Id} not found or access denied.");

        _context.MaintenanceWorkOrders.Update(workOrder);
        await _context.SaveChangesAsync();
        return workOrder;
    }

    public async Task DeleteAsync(Guid id)
    {
        var workOrder = await _context.MaintenanceWorkOrders
            .FirstOrDefaultAsync(w => w.Id == id && w.CompanyId == _tenantContext.CompanyId);

        if (workOrder != null)
        {
            _context.MaintenanceWorkOrders.Remove(workOrder);
            await _context.SaveChangesAsync();
        }
    }
}
