using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IMaintenanceWorkOrderService
{
    Task<IEnumerable<MaintenanceWorkOrderDto>> GetAllAsync();
    Task<MaintenanceWorkOrderDto?> GetByIdAsync(Guid id);
    Task<MaintenanceWorkOrderDto> CreateAsync(CreateMaintenanceWorkOrderRequest request);
    Task<MaintenanceWorkOrderDto> UpdateStatusAsync(Guid id, UpdateMaintenanceWorkOrderStatusRequest request);
    Task DeleteAsync(Guid id);
}
