using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IMaintenanceWorkOrderRepository
{
    Task<IEnumerable<MaintenanceWorkOrder>> GetAllAsync();
    Task<MaintenanceWorkOrder?> GetByIdAsync(Guid id);
    Task<MaintenanceWorkOrder> CreateAsync(MaintenanceWorkOrder workOrder);
    Task<MaintenanceWorkOrder> UpdateAsync(MaintenanceWorkOrder workOrder);
    Task DeleteAsync(Guid id);
}
