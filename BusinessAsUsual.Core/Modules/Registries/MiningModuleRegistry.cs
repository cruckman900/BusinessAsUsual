using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for Mining module navigation, dashboard cards, and breadcrumb submodules.
    /// Mirrors InventoryModuleRegistry's shape.
    /// </summary>
    public static class MiningModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "mining",
            Name = "Mining",
            Icon = Icons.Material.Filled.Terrain,
            Route = "/mining",
            Description = "Manage extraction sites, material extraction, equipment, and safety incidents.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "sites",
                    Title = "Extraction Sites",
                    Description = "Manage mines, quarries, and extraction site operations.",
                    Icon = Icons.Material.Filled.Terrain,
                    StatKey = "TotalSites",
                    StatSuffix = "Sites",
                    CardColor = Color.Primary,
                    CardButtonLabel = "Manage Sites",
                    Actions = new()
                    {
                        new() { Label = "Extraction Sites", Route = "/mining/sites", Icon = Icons.Material.Filled.Terrain, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "extractions",
                    Title = "Material Extraction",
                    Description = "Track extracted material batches from extraction through transport.",
                    Icon = Icons.Material.Filled.Landslide,
                    StatKey = "TotalExtractions",
                    StatSuffix = "Batches",
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Manage Extraction",
                    Actions = new()
                    {
                        new() { Label = "Material Extraction", Route = "/mining/extractions", Icon = Icons.Material.Filled.Landslide, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "equipment",
                    Title = "Equipment",
                    Description = "Track heavy equipment, inspections, and operational status.",
                    Icon = Icons.Material.Filled.Construction,
                    StatKey = "TotalEquipment",
                    StatSuffix = "Assets",
                    CardColor = Color.Info,
                    CardButtonLabel = "Manage Equipment",
                    Actions = new()
                    {
                        new() { Label = "Equipment", Route = "/mining/equipment", Icon = Icons.Material.Filled.Construction, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "safety",
                    Title = "Safety Incidents",
                    Description = "Report and track safety incidents; high-severity events notify Logistics automatically.",
                    Icon = Icons.Material.Filled.Warning,
                    StatKey = "OpenIncidents",
                    StatSuffix = "Open",
                    CardColor = Color.Error,
                    CardButtonLabel = "Manage Safety",
                    Actions = new()
                    {
                        new() { Label = "Safety Incidents", Route = "/mining/safety", Icon = Icons.Material.Filled.Warning, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "environmental-readings",
                    Title = "Environmental Readings",
                    Description = "Log and monitor air quality, water discharge, tailings, noise, and vibration readings.",
                    Icon = Icons.Material.Filled.Science,
                    StatKey = "EnvironmentalExceedances",
                    StatSuffix = "Exceedances",
                    CardColor = Color.Warning,
                    CardButtonLabel = "Manage Readings",
                    Actions = new()
                    {
                        new() { Label = "Environmental Readings", Route = "/mining/environmental-readings", Icon = Icons.Material.Filled.Science, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "permits",
                    Title = "Permits & Licensing",
                    Description = "Track operating permits, mining leases, and other regulatory licenses, including renewals.",
                    Icon = Icons.Material.Filled.Gavel,
                    StatKey = "PermitsExpiringSoon",
                    StatSuffix = "Expiring Soon",
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Permits",
                    Actions = new()
                    {
                        new() { Label = "Permits & Licensing", Route = "/mining/permits", Icon = Icons.Material.Filled.Gavel, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "maintenance",
                    Title = "Maintenance Work Orders",
                    Description = "Track scheduled and unscheduled equipment maintenance, labor, cost, and parts consumed.",
                    Icon = Icons.Material.Filled.Build,
                    StatKey = "OpenWorkOrders",
                    StatSuffix = "Open",
                    CardColor = Color.Dark,
                    CardButtonLabel = "Manage Maintenance",
                    Actions = new()
                    {
                        new() { Label = "Maintenance Work Orders", Route = "/mining/maintenance", Icon = Icons.Material.Filled.Build, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "reliability",
                    Title = "Equipment Reliability",
                    Description = "Inspection history, downtime tracking, MTBF/MTTR metrics, and engine-hours/odometer utilization.",
                    Icon = Icons.Material.Filled.Speed,
                    StatKey = "EquipmentInDowntime",
                    StatSuffix = "Down",
                    CardColor = Color.Surface,
                    CardButtonLabel = "View Reliability",
                    Actions = new()
                    {
                        new() { Label = "Equipment Reliability", Route = "/mining/reliability", Icon = Icons.Material.Filled.Speed, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "production-analytics",
                    Title = "Production Analytics",
                    Description = "Production targets vs. actuals, grade/quality trends, shift production logs, and yield/recovery rates.",
                    Icon = Icons.Material.Filled.Insights,
                    StatKey = "TargetsOnTrack",
                    StatSuffix = "On Track",
                    CardColor = Color.Success,
                    CardButtonLabel = "View Analytics",
                    Actions = new()
                    {
                        new() { Label = "Production Analytics", Route = "/mining/production-analytics", Icon = Icons.Material.Filled.Insights, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
