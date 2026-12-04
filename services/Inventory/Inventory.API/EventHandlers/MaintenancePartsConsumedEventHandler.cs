using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Inventory.Domain.Interfaces;
using Inventory.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.API.EventHandlers;

/// <summary>
/// Handles MaintenancePartsConsumedIntegrationEvent from the Mining module by
/// decrementing inventory stock quantities for any part usage line that
/// references a known Inventory ProductId. Lines without a ProductId (e.g.
/// one-off/unlisted parts) are skipped and only logged.
/// </summary>
public class MaintenancePartsConsumedEventHandler : IIntegrationEventHandler<MaintenancePartsConsumedIntegrationEvent>
{
    private readonly IStockItemRepository _stockRepository;
    private readonly IInventoryTransactionRepository _transactionRepository;
    private readonly ILogger<MaintenancePartsConsumedEventHandler> _logger;

    public MaintenancePartsConsumedEventHandler(
        IStockItemRepository stockRepository,
        IInventoryTransactionRepository transactionRepository,
        ILogger<MaintenancePartsConsumedEventHandler> logger)
    {
        _stockRepository = stockRepository;
        _transactionRepository = transactionRepository;
        _logger = logger;
    }

    public async Task HandleAsync(MaintenancePartsConsumedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "🔧 Processing MaintenancePartsConsumed event for Work Order {WorkOrderId} ({PartCount} part lines)",
            @event.WorkOrderId, @event.Parts.Count);

        foreach (var part in @event.Parts)
        {
            if (part.ProductId is not Guid productId)
            {
                _logger.LogInformation(
                    "ℹ️  Skipping stock decrement for unlisted part '{PartName}' (no ProductId)",
                    part.PartName);
                continue;
            }

            try
            {
                var allStockItems = await _stockRepository.GetAllAsync();
                var stockItems = allStockItems.Where(si => si.ProductId == productId).ToList();

                if (!stockItems.Any())
                {
                    _logger.LogWarning(
                        "⚠️  No stock items found for part {PartName} (ProductId: {ProductId})",
                        part.PartName, productId);
                    continue;
                }

                var remainingQuantity = part.QuantityUsed;

                foreach (var stockItem in stockItems.OrderByDescending(s => s.QuantityOnHand))
                {
                    if (remainingQuantity <= 0) break;

                    var quantityToDecrement = Math.Min(stockItem.QuantityOnHand, remainingQuantity);
                    if (quantityToDecrement <= 0) continue;

                    stockItem.QuantityOnHand -= quantityToDecrement;
                    stockItem.UpdatedAt = DateTime.UtcNow;
                    await _stockRepository.UpdateAsync(stockItem);

                    var transaction = new InventoryTransaction
                    {
                        ProductId = stockItem.ProductId,
                        WarehouseId = stockItem.WarehouseId,
                        Type = TransactionType.StockAdjustment,
                        Quantity = -quantityToDecrement,
                        UnitCost = 0,
                        ReferenceType = "MiningMaintenanceWorkOrder",
                        ReferenceId = @event.WorkOrderId,
                        TransactionDate = @event.CompletedAtUtc,
                        Notes = $"Stock decremented for maintenance on {@event.EquipmentName} (Work Order {@event.WorkOrderId})",
                        CreatedBy = "MiningEventHandler"
                    };
                    await _transactionRepository.AddAsync(transaction);

                    remainingQuantity -= quantityToDecrement;

                    _logger.LogInformation(
                        "✅ Decremented {Quantity} of {PartName} for maintenance work order {WorkOrderId}",
                        quantityToDecrement, part.PartName, @event.WorkOrderId);
                }

                if (remainingQuantity > 0)
                {
                    _logger.LogWarning(
                        "⚠️  Insufficient stock for part {PartName}: needed {Needed} but could only decrement {Decremented}",
                        part.PartName, part.QuantityUsed, part.QuantityUsed - remainingQuantity);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Failed to decrement stock for part {PartName} in work order {WorkOrderId}",
                    part.PartName, @event.WorkOrderId);
            }
        }

        _logger.LogInformation("✅ Completed MaintenancePartsConsumed event processing for Work Order {WorkOrderId}", @event.WorkOrderId);
    }
}
