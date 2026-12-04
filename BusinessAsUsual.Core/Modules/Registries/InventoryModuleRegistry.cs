using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for Inventory module navigation, dashboard cards, and breadcrumb submodules.
    /// Replaces Inventory.Web/Components/Pages/Dashboard.razor's hand-written module cards and
    /// ModuleDiscoveryService.GetFallbackModules()'s hardcoded "inventory" NavigationItems.
    /// </summary>
    public static class InventoryModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "inventory",
            Name = "Inventory",
            Icon = Icons.Material.Filled.Inventory2,
            Route = "/inventory",
            Description = "Manage products, warehouses, stock levels, and purchase orders.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "products",
                    Title = "Products",
                    Description = "Manage product catalog, SKUs, pricing, and categories.",
                    Icon = Icons.Material.Filled.Inventory,
                    StatKey = "TotalProducts",
                    StatSuffix = "Products",
                    CardColor = Color.Primary,
                    CardButtonLabel = "Manage Products",
                    Actions = new()
                    {
                        new() { Label = "Products", Route = "/inventory/products", Icon = Icons.Material.Filled.Inventory, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "warehouses",
                    Title = "Warehouses",
                    Description = "Manage warehouse locations, capacity, and operations.",
                    Icon = Icons.Material.Filled.Warehouse,
                    StatKey = "TotalWarehouses",
                    StatSuffix = "Warehouses",
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Manage Warehouses",
                    Actions = new()
                    {
                        new() { Label = "Warehouses", Route = "/inventory/warehouses", Icon = Icons.Material.Filled.Warehouse, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "stock",
                    Title = "Stock Management",
                    Description = "View stock levels, adjustments, and transfers across all warehouses.",
                    Icon = Icons.Material.Filled.Inventory2,
                    StatKey = "TotalItemsInStock",
                    StatSuffix = "Items in Stock",
                    CardColor = Color.Info,
                    CardButtonLabel = "Manage Stock",
                    Actions = new()
                    {
                        new() { Label = "Stock Management", Route = "/inventory/stock", Icon = Icons.Material.Filled.Inventory2, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Stock Items", Route = "/inventory/stock/items", Icon = Icons.Material.Filled.ListAlt, Kind = ModuleActionKind.View },
                        new() { Label = "Adjustments", Route = "/inventory/stock/adjustments", Icon = Icons.Material.Filled.Edit, Kind = ModuleActionKind.View },
                        new() { Label = "Transfers", Route = "/inventory/stock/transfers", Icon = Icons.Material.Filled.SwapHoriz, Kind = ModuleActionKind.View },
                        new() { Label = "Cycle Counts", Route = "/inventory/stock/cycle-counts", Icon = Icons.Material.Filled.FactCheck, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "purchase-orders",
                    Title = "Purchase Orders",
                    Description = "Create and track purchase orders to suppliers.",
                    Icon = Icons.Material.Filled.ShoppingCart,
                    StatKey = "ActivePurchaseOrders",
                    StatSuffix = "Active",
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Purchase Orders",
                    Actions = new()
                    {
                        new() { Label = "Purchase Orders", Route = "/inventory/purchase-orders", Icon = Icons.Material.Filled.ShoppingCart, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "suppliers",
                    Title = "Suppliers",
                    Description = "Manage supplier directory, contacts, and vendor relationships.",
                    Icon = Icons.Material.Filled.LocalShipping,
                    CardColor = Color.Warning,
                    CardButtonLabel = "Manage Suppliers",
                    Actions = new()
                    {
                        new() { Label = "Suppliers", Route = "/inventory/suppliers", Icon = Icons.Material.Filled.LocalShipping, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "reports",
                    Title = "Reports",
                    Description = "Generate reports and analytics for inventory performance and valuation.",
                    Icon = Icons.Material.Filled.Assessment,
                    CardColor = Color.Dark,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reports", Route = "/inventory/reports", Icon = Icons.Material.Filled.Assessment, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
