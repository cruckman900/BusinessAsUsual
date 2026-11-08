using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for Platform module navigation, dashboard cards, and breadcrumb submodules.
    /// Replaces: ModuleDiscoveryService.GetFallbackModules()'s hardcoded "platform" NavigationItems and
    /// Platform.Web/Components/Pages/Home.razor's hand-written insight/module cards.
    /// </summary>
    public static class PlatformModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "platform",
            Name = "Platform",
            Icon = Icons.Material.Filled.AdminPanelSettings,
            Route = "/platform",
            Description = "System administration, users, roles, and platform settings.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "users",
                    Title = "User Management",
                    Description = "Manage system users, roles, and access permissions.",
                    Icon = Icons.Material.Filled.ManageAccounts,
                    StatKey = "TotalUsers",
                    StatSuffix = "Users",
                    CardColor = Color.Primary,
                    CardButtonLabel = "View Users",
                    Actions = new()
                    {
                        new() { Label = "Users", Route = "/platform/users", Icon = Icons.Material.Filled.People, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Roles", Route = "/platform/roles", Icon = Icons.Material.Filled.AdminPanelSettings, Kind = ModuleActionKind.View },
                        new() { Label = "Permissions", Route = "/platform/permissions", Icon = Icons.Material.Filled.Lock, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "audit",
                    Title = "Audit Logs",
                    Description = "Review system and security events across the platform.",
                    Icon = Icons.Material.Filled.History,
                    StatKey = "TotalAuditEvents",
                    StatSuffix = "Events",
                    CardColor = Color.Info,
                    CardButtonLabel = "View Audit Logs",
                    Actions = new()
                    {
                        new() { Label = "System Events", Route = "/platform/audit/system", Icon = Icons.Material.Filled.Event, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Security Events", Route = "/platform/audit/security", Icon = Icons.Material.Filled.Security, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "notifications",
                    Title = "Notifications",
                    Description = "View and manage system notifications.",
                    Icon = Icons.Material.Filled.Notifications,
                    StatKey = "UnreadNotifications",
                    StatSuffix = "Unread",
                    CardColor = Color.Warning,
                    CardButtonLabel = "View Notifications",
                    Actions = new()
                    {
                        new() { Label = "Notifications", Route = "/platform/notifications", Icon = Icons.Material.Filled.Notifications, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "import",
                    Title = "Data Import",
                    Description = "Import data from CSV or Excel files and review import history.",
                    Icon = Icons.Material.Filled.Upload,
                    CardColor = Color.Success,
                    CardButtonLabel = "Import Data",
                    Actions = new()
                    {
                        new() { Label = "Import Data", Route = "/platform/import", Icon = Icons.Material.Filled.Upload, Kind = ModuleActionKind.Create, PrimaryCardAction = true },
                        new() { Label = "Import History", Route = "/platform/import/history", Icon = Icons.Material.Filled.History, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "reporting",
                    Title = "Reporting",
                    Description = "System reports and analytics across the platform.",
                    Icon = Icons.Material.Filled.BarChart,
                    StatKey = "TotalReports",
                    StatSuffix = "Reports",
                    CardColor = Color.Info,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reporting", Route = "/platform/reporting", Icon = Icons.Material.Filled.BarChart, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "integrations",
                    Title = "Integrations",
                    Description = "Connect and manage third-party integrations and APIs.",
                    Icon = Icons.Material.Filled.Extension,
                    StatKey = "ActiveIntegrations",
                    StatSuffix = "Active",
                    CardColor = Color.Success,
                    CardButtonLabel = "Manage Integrations",
                    Actions = new()
                    {
                        new() { Label = "Integrations", Route = "/platform/integrations", Icon = Icons.Material.Filled.Extension, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "localization",
                    Title = "Localization",
                    Description = "Manage supported languages and regional settings.",
                    Icon = Icons.Material.Filled.Language,
                    StatKey = "ActiveLanguages",
                    StatSuffix = "Languages",
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Localization",
                    Actions = new()
                    {
                        new() { Label = "Localization", Route = "/platform/localization", Icon = Icons.Material.Filled.Language, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "settings",
                    Title = "System Settings",
                    Description = "Configure global system settings and preferences.",
                    Icon = Icons.Material.Filled.Settings,
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Open Settings",
                    ShowOnDashboard = false,
                    Actions = new()
                    {
                        new() { Label = "Settings", Route = "/platform/settings", Icon = Icons.Material.Filled.Settings, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
