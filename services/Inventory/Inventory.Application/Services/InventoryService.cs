using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;

namespace Inventory.Application.Services;

/// <summary>
/// Repository-backed implementation of IInventoryService for shell/UI environments.
/// Aggregates product, stock, warehouse, supplier, and purchase order repositories to
/// surface real seeded data instead of the empty <see cref="MockInventoryService"/>.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockItemRepository _stockItemRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IInventoryTransactionRepository _transactionRepository;

    public InventoryService(
        IProductRepository productRepository,
        IStockItemRepository stockItemRepository,
        IWarehouseRepository warehouseRepository,
        ISupplierRepository supplierRepository,
        IPurchaseOrderRepository purchaseOrderRepository,
        IInventoryTransactionRepository transactionRepository)
    {
        _productRepository = productRepository;
        _stockItemRepository = stockItemRepository;
        _warehouseRepository = warehouseRepository;
        _supplierRepository = supplierRepository;
        _purchaseOrderRepository = purchaseOrderRepository;
        _transactionRepository = transactionRepository;
    }

    // Product operations
    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var result = new List<ProductDto>();
        foreach (var product in products)
        {
            result.Add(await MapProductAsync(product));
        }
        return result;
    }

    public async Task<ProductDto?> GetProductByIdAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        return product == null ? null : await MapProductAsync(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Description = dto.Description,
            SKU = dto.SKU,
            Barcode = dto.Barcode,
            Cost = dto.Cost,
            Price = dto.Price,
            ReorderPoint = dto.ReorderPoint,
            ReorderQuantity = dto.ReorderQuantity,
            Category = dto.Category,
            UnitOfMeasure = dto.UnitOfMeasure,
            IsTrackedInventory = dto.IsTrackedInventory,
            ImageUrl = dto.ImageUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _productRepository.AddAsync(product);
        return await MapProductAsync(created);
    }

    public async Task<ProductDto> UpdateProductAsync(UpdateProductDto dto)
    {
        var existing = await _productRepository.GetByIdAsync(dto.Id);
        if (existing == null)
            throw new InvalidOperationException($"Product with ID {dto.Id} not found");

        existing.Name = dto.Name;
        existing.Description = dto.Description;
        existing.SKU = dto.SKU;
        existing.Barcode = dto.Barcode;
        existing.Cost = dto.Cost;
        existing.Price = dto.Price;
        existing.ReorderPoint = dto.ReorderPoint;
        existing.ReorderQuantity = dto.ReorderQuantity;
        existing.Category = dto.Category;
        existing.UnitOfMeasure = dto.UnitOfMeasure;
        existing.IsActive = dto.IsActive;
        existing.IsTrackedInventory = dto.IsTrackedInventory;
        existing.ImageUrl = dto.ImageUrl;

        var updated = await _productRepository.UpdateAsync(existing);
        return await MapProductAsync(updated);
    }

    public async Task<bool> DeleteProductAsync(Guid id)
    {
        await _productRepository.DeleteAsync(id);
        return true;
    }

    // Stock operations
    public async Task<IEnumerable<StockItemDto>> GetStockByProductIdAsync(Guid productId)
    {
        var stockItems = await _stockItemRepository.GetByProductIdAsync(productId);
        return await MapStockItemsAsync(stockItems);
    }

    public async Task<StockSummaryDto?> GetStockSummaryByProductIdAsync(Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null) return null;

        var stockItems = (await _stockItemRepository.GetByProductIdAsync(productId)).ToList();
        var stockDtos = await MapStockItemsAsync(stockItems);

        return new StockSummaryDto
        {
            ProductId = product.Id,
            ProductName = product.Name,
            ProductSKU = product.SKU,
            TotalOnHand = stockItems.Sum(s => s.QuantityOnHand),
            TotalAllocated = stockItems.Sum(s => s.QuantityAllocated),
            TotalAvailable = stockItems.Sum(s => s.QuantityAvailable),
            TotalValue = stockItems.Sum(s => s.QuantityOnHand * s.AverageCost),
            LocationBreakdown = stockDtos.ToList()
        };
    }

    public async Task<IEnumerable<StockItemDto>> GetLowStockItemsAsync()
    {
        var lowStockProducts = (await _productRepository.GetLowStockAsync()).ToList();
        var result = new List<StockItemDto>();
        foreach (var product in lowStockProducts)
        {
            var stockItems = await _stockItemRepository.GetByProductIdAsync(product.Id);
            result.AddRange(await MapStockItemsAsync(stockItems));
        }
        return result;
    }

    public async Task<IEnumerable<StockItemDto>> GetAllStockItemsAsync()
    {
        var stockItems = await _stockItemRepository.GetAllAsync();
        return await MapStockItemsAsync(stockItems);
    }

    // Warehouse operations
    public async Task<IEnumerable<WarehouseDto>> GetAllWarehousesAsync()
    {
        var warehouses = await _warehouseRepository.GetAllAsync();
        return warehouses.Select(MapWarehouse);
    }

    public async Task<WarehouseDto?> GetWarehouseByIdAsync(Guid id)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id);
        return warehouse == null ? null : MapWarehouse(warehouse);
    }

    public async Task<bool> DeleteWarehouseAsync(Guid id)
    {
        await _warehouseRepository.DeleteAsync(id);
        return true;
    }

    // Supplier operations
    public async Task<IEnumerable<SupplierDto>> GetAllSuppliersAsync()
    {
        var suppliers = await _supplierRepository.GetAllAsync();
        return suppliers.Select(MapSupplier);
    }

    public async Task<bool> DeleteSupplierAsync(Guid id)
    {
        await _supplierRepository.DeleteAsync(id);
        return true;
    }

    // Purchase Order operations
    public async Task<IEnumerable<PurchaseOrderDto>> GetAllPurchaseOrdersAsync()
    {
        var orders = await _purchaseOrderRepository.GetAllAsync();
        return orders.Select(MapPurchaseOrder);
    }

    public async Task<bool> DeletePurchaseOrderAsync(Guid id)
    {
        await _purchaseOrderRepository.DeleteAsync(id);
        return true;
    }

    public async Task<PurchaseOrderDto> ReceivePurchaseOrderAsync(Guid id)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id);
        if (order == null)
            throw new InvalidOperationException($"Purchase order with ID {id} not found");

        order.Status = PurchaseOrderStatus.Received;
        order.ActualDeliveryDate = DateTime.UtcNow;
        var updated = await _purchaseOrderRepository.UpdateAsync(order);
        return MapPurchaseOrder(updated);
    }

    // Inventory Transaction operations
    public async Task<IEnumerable<InventoryTransactionDto>> GetAllInventoryTransactionsAsync()
    {
        var transactions = await _transactionRepository.GetAllAsync();
        return transactions.Select(MapTransaction);
    }

    // Mapping helpers
    private async Task<ProductDto> MapProductAsync(Product product)
    {
        var stockItems = await _stockItemRepository.GetByProductIdAsync(product.Id);
        var totalStock = stockItems.Sum(s => s.QuantityAvailable);

        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            SKU = product.SKU,
            Barcode = product.Barcode,
            Cost = product.Cost,
            Price = product.Price,
            ReorderPoint = product.ReorderPoint,
            ReorderQuantity = product.ReorderQuantity,
            Category = product.Category,
            UnitOfMeasure = product.UnitOfMeasure,
            IsActive = product.IsActive,
            IsTrackedInventory = product.IsTrackedInventory,
            ImageUrl = product.ImageUrl,
            TotalStock = totalStock
        };
    }

    private async Task<List<StockItemDto>> MapStockItemsAsync(IEnumerable<StockItem> stockItems)
    {
        var result = new List<StockItemDto>();
        foreach (var item in stockItems)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(item.WarehouseId);

            result.Add(new StockItemDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = product?.Name ?? string.Empty,
                ProductSKU = product?.SKU ?? string.Empty,
                WarehouseId = item.WarehouseId,
                WarehouseName = warehouse?.Name ?? string.Empty,
                BinLocationId = item.BinLocationId,
                QuantityOnHand = item.QuantityOnHand,
                QuantityAllocated = item.QuantityAllocated,
                QuantityAvailable = item.QuantityAvailable,
                AverageCost = item.AverageCost,
                LastStockDate = item.LastStockDate
            });
        }
        return result;
    }

    private static WarehouseDto MapWarehouse(Warehouse warehouse) => new()
    {
        Id = warehouse.Id,
        Name = warehouse.Name,
        Code = warehouse.Code,
        Address = warehouse.Address,
        City = warehouse.City,
        State = warehouse.State,
        ZipCode = warehouse.ZipCode,
        Country = warehouse.Country,
        ManagerName = warehouse.ManagerName,
        Phone = warehouse.Phone,
        Email = warehouse.Email,
        IsActive = warehouse.IsActive,
        TotalStockItems = warehouse.StockItems?.Count ?? 0,
        BinLocationCount = warehouse.BinLocations?.Count ?? 0
    };

    private static SupplierDto MapSupplier(Supplier supplier) => new()
    {
        Id = supplier.Id,
        Name = supplier.Name,
        Code = supplier.Code,
        ContactName = supplier.ContactName,
        Email = supplier.Email,
        Phone = supplier.Phone,
        Website = supplier.Website,
        Address = supplier.Address,
        City = supplier.City,
        State = supplier.State,
        ZipCode = supplier.ZipCode,
        Country = supplier.Country,
        PaymentTerms = supplier.PaymentTerms,
        CreditLimit = supplier.CreditLimit,
        IsActive = supplier.IsActive
    };

    private static PurchaseOrderDto MapPurchaseOrder(PurchaseOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        SupplierId = order.SupplierId,
        SupplierName = order.Supplier?.Name ?? string.Empty,
        WarehouseId = order.WarehouseId,
        WarehouseName = order.Warehouse?.Name ?? string.Empty,
        OrderDate = order.OrderDate,
        ExpectedDeliveryDate = order.ExpectedDeliveryDate,
        ActualDeliveryDate = order.ActualDeliveryDate,
        Status = order.Status.ToString(),
        SubTotal = order.SubTotal,
        TaxAmount = order.TaxAmount,
        ShippingCost = order.ShippingCost,
        Total = order.Total,
        Notes = order.Notes,
        Lines = (order.Lines ?? new List<PurchaseOrderLine>()).Select(line => new PurchaseOrderLineDto
        {
            Id = line.Id,
            ProductId = line.ProductId,
            ProductName = line.Product?.Name ?? string.Empty,
            ProductSKU = line.Product?.SKU ?? string.Empty,
            QuantityOrdered = line.Quantity,
            QuantityReceived = line.QuantityReceived,
            UnitPrice = line.UnitPrice,
            TaxRate = line.TaxRate,
            LineTotal = line.LineTotal
        }).ToList()
    };

    private static InventoryTransactionDto MapTransaction(InventoryTransaction transaction) => new()
    {
        Id = transaction.Id,
        ProductId = transaction.ProductId,
        ProductName = transaction.Product?.Name ?? string.Empty,
        ProductSKU = transaction.Product?.SKU ?? string.Empty,
        WarehouseId = transaction.WarehouseId,
        WarehouseName = transaction.Warehouse?.Name ?? string.Empty,
        TransactionType = transaction.Type.ToString(),
        Quantity = transaction.Quantity,
        UnitCost = transaction.UnitCost,
        TotalCost = transaction.TotalCost,
        RunningBalance = transaction.RunningBalance,
        ReferenceNumber = transaction.ReferenceNumber,
        Notes = transaction.Notes,
        TransactionDate = transaction.TransactionDate,
        CreatedBy = transaction.CreatedBy
    };
}
