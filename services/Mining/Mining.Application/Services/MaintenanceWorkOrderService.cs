using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Manages equipment maintenance work orders. Completing a work order with
/// parts usage publishes <see cref="MaintenancePartsConsumedIntegrationEvent"/>
/// so the Inventory module can decrement stock for any listed parts, and also
/// closes out any open DowntimeEvent for the equipment (for MTTR calculation).
/// </summary>
public class MaintenanceWorkOrderService : IMaintenanceWorkOrderService
{
    private readonly IMaintenanceWorkOrderRepository _repository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IDowntimeEventRepository _downtimeRepository;
    private readonly IMiningAuditLogRepository _auditLogRepository;
    private readonly IEventBus _eventBus;

    public MaintenanceWorkOrderService(
        IMaintenanceWorkOrderRepository repository,
        IEquipmentRepository equipmentRepository,
        IDowntimeEventRepository downtimeRepository,
        IMiningAuditLogRepository auditLogRepository,
        IEventBus eventBus)
    {
        _repository = repository;
        _equipmentRepository = equipmentRepository;
        _downtimeRepository = downtimeRepository;
        _auditLogRepository = auditLogRepository;
        _eventBus = eventBus;
    }

    public async Task<IEnumerable<MaintenanceWorkOrderDto>> GetAllAsync()
    {
        var workOrders = await _repository.GetAllAsync();
        return workOrders.Select(MapToDto);
    }

    public async Task<MaintenanceWorkOrderDto?> GetByIdAsync(Guid id)
    {
        var workOrder = await _repository.GetByIdAsync(id);
        return workOrder == null ? null : MapToDto(workOrder);
    }

    public async Task<MaintenanceWorkOrderDto> CreateAsync(CreateMaintenanceWorkOrderRequest request)
    {
        Enum.TryParse<MaintenanceWorkOrderType>(request.WorkOrderType, out var type);

        var workOrder = new MaintenanceWorkOrder
        {
            EquipmentId = request.EquipmentId,
            Title = request.Title,
            Description = request.Description,
            WorkOrderType = type == default ? MaintenanceWorkOrderType.Scheduled : type,
            Status = MaintenanceWorkOrderStatus.Open,
            OpenedDate = DateTime.UtcNow,
            LaborHours = request.LaborHours,
            Cost = request.Cost,
            PerformedBy = request.PerformedBy,
            PartsUsed = request.PartsUsed.Select(p => new MaintenancePartUsage
            {
                ProductId = p.ProductId,
                PartName = p.PartName,
                QuantityUsed = p.QuantityUsed,
                UnitCost = p.UnitCost
            }).ToList()
        };

        var created = await _repository.CreateAsync(workOrder);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(MaintenanceWorkOrder),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"Type={created.WorkOrderType}, Equipment={created.EquipmentId}"
        });

        return MapToDto(created);
    }

    public async Task<MaintenanceWorkOrderDto> UpdateStatusAsync(Guid id, UpdateMaintenanceWorkOrderStatusRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Maintenance work order {id} not found");

        if (!Enum.TryParse<MaintenanceWorkOrderStatus>(request.Status, out var status))
        {
            throw new ArgumentException($"Invalid status: {request.Status}");
        }

        var oldStatus = existing.Status;
        existing.Status = status;
        existing.UpdatedAt = DateTime.UtcNow;

        if (status == MaintenanceWorkOrderStatus.Completed)
        {
            existing.CompletedDate ??= DateTime.UtcNow;
        }

        var updated = await _repository.UpdateAsync(existing);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = updated.CompanyId,
            EntityType = nameof(MaintenanceWorkOrder),
            EntityId = updated.Id,
            Action = "StatusChanged",
            OldValue = oldStatus.ToString(),
            NewValue = updated.Status.ToString()
        });

        // On completion: close out any open downtime for this equipment (MTTR) and
        // notify Inventory of any parts consumed so stock can be decremented.
        if (status == MaintenanceWorkOrderStatus.Completed)
        {
            var openDowntime = (await _downtimeRepository.GetByEquipmentIdAsync(updated.EquipmentId))
                .FirstOrDefault(d => d.EndedAtUtc == null);
            if (openDowntime != null)
            {
                openDowntime.EndedAtUtc = updated.CompletedDate ?? DateTime.UtcNow;
                openDowntime.MaintenanceWorkOrderId = updated.Id;
                await _downtimeRepository.UpdateAsync(openDowntime);
            }

            if (updated.PartsUsed.Count > 0)
            {
                var equipment = await _equipmentRepository.GetByIdAsync(updated.EquipmentId);

                await _eventBus.PublishAsync(new MaintenancePartsConsumedIntegrationEvent
                {
                    CompanyId = updated.CompanyId,
                    WorkOrderId = updated.Id,
                    EquipmentId = updated.EquipmentId,
                    EquipmentName = equipment?.Name ?? "Unknown Equipment",
                    Parts = updated.PartsUsed.Select(p => new MaintenancePartConsumedLine
                    {
                        ProductId = p.ProductId,
                        PartName = p.PartName,
                        QuantityUsed = p.QuantityUsed
                    }).ToList(),
                    CompletedAtUtc = updated.CompletedDate ?? DateTime.UtcNow
                });
            }
        }

        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        var existing = await _repository.GetByIdAsync(id);
        await _repository.DeleteAsync(id);

        if (existing != null)
        {
            await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
            {
                CompanyId = existing.CompanyId,
                EntityType = nameof(MaintenanceWorkOrder),
                EntityId = id,
                Action = "Deleted"
            });
        }
    }

    private static MaintenanceWorkOrderDto MapToDto(MaintenanceWorkOrder workOrder)
    {
        return new MaintenanceWorkOrderDto
        {
            Id = workOrder.Id,
            EquipmentId = workOrder.EquipmentId,
            EquipmentName = workOrder.Equipment?.Name,
            Title = workOrder.Title,
            Description = workOrder.Description,
            WorkOrderType = workOrder.WorkOrderType.ToString(),
            Status = workOrder.Status.ToString(),
            OpenedDate = workOrder.OpenedDate,
            CompletedDate = workOrder.CompletedDate,
            LaborHours = workOrder.LaborHours,
            Cost = workOrder.Cost,
            PerformedBy = workOrder.PerformedBy,
            PartsUsed = workOrder.PartsUsed.Select(p => new MaintenancePartUsageDto
            {
                Id = p.Id,
                ProductId = p.ProductId,
                PartName = p.PartName,
                QuantityUsed = p.QuantityUsed,
                UnitCost = p.UnitCost
            }).ToList()
        };
    }
}
