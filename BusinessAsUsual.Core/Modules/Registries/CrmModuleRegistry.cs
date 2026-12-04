using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for CRM module navigation, dashboard cards, and breadcrumb submodules.
    /// Replaces the hand-written CRM dashboard card grid, the CRM section of
    /// ModuleDiscoveryService.GetFallbackModules(), and any hand-maintained CRM breadcrumb lists.
    /// </summary>
    public static class CrmModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "crm",
            Name = "CRM",
            Icon = Icons.Material.Filled.ContactPhone,
            Route = "/crm",
            Description = "Manage leads, opportunities, customers, and activities.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "leads",
                    Title = "Leads",
                    Description = "Track and qualify incoming leads before converting them to customers.",
                    Icon = Icons.Material.Filled.PersonSearch,
                    StatKey = "TotalLeads",
                    StatSuffix = "Active",
                    CardColor = Color.Primary,
                    CardButtonLabel = "Manage Leads",
                    Actions = new()
                    {
                        new() { Label = "Lead Management", Route = "/crm/leads-hub", Icon = Icons.Material.Filled.PersonSearch, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "All Leads", Route = "/crm/leads", Icon = Icons.Material.Filled.List, Kind = ModuleActionKind.View },
                        new() { Label = "Add Lead", Route = "/crm/leads/create", Icon = Icons.Material.Filled.PersonAdd, Kind = ModuleActionKind.Create },
                        new() { Label = "Lead Scoring", Route = "/crm/lead-scoring", Icon = Icons.Material.Filled.Score, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "opportunities",
                    Title = "Opportunities",
                    Description = "Track deals through your sales pipeline from open to close.",
                    Icon = Icons.Material.Filled.Handshake,
                    StatKey = "ActiveOpportunities",
                    StatSuffix = "Active",
                    CardColor = Color.Success,
                    CardButtonLabel = "Manage Opportunities",
                    Actions = new()
                    {
                        new() { Label = "Opportunity Management", Route = "/crm/opportunities-hub", Icon = Icons.Material.Filled.Handshake, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "All Opportunities", Route = "/crm/opportunities", Icon = Icons.Material.Filled.List, Kind = ModuleActionKind.View },
                        new() { Label = "Pipeline Board", Route = "/crm/pipeline", Icon = Icons.Material.Filled.ViewKanban, Kind = ModuleActionKind.View },
                        new() { Label = "Add Opportunity", Route = "/crm/opportunities/create", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create }
                    }
                },
                new()
                {
                    Key = "customers",
                    Title = "Customers",
                    Description = "View and manage customer accounts, contacts, and history.",
                    Icon = Icons.Material.Filled.Business,
                    StatKey = "TotalCustomers",
                    StatSuffix = "Total",
                    CardColor = Color.Info,
                    CardButtonLabel = "View Customers",
                    Actions = new()
                    {
                        new() { Label = "All Customers", Route = "/crm/customers", Icon = Icons.Material.Filled.List, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Add Customer", Route = "/crm/customers/new", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create }
                    }
                },
                new()
                {
                    Key = "activities",
                    Title = "Activities",
                    Description = "Calls, meetings, tasks, and emails logged against your records.",
                    Icon = Icons.Material.Filled.Event,
                    StatKey = "LiveActivities",
                    StatSuffix = "Live",
                    CardColor = Color.Warning,
                    CardButtonLabel = "View Activities",
                    Actions = new()
                    {
                        new() { Label = "Activities", Route = "/crm/activities", Icon = Icons.Material.Filled.Event, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "email-templates",
                    Title = "Email Templates",
                    Description = "Create and manage reusable email templates for outreach.",
                    Icon = Icons.Material.Filled.Email,
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Manage Templates",
                    Actions = new()
                    {
                        new() { Label = "Email Templates", Route = "/crm/email-templates", Icon = Icons.Material.Filled.Email, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "reports",
                    Title = "Reports & Analytics",
                    Description = "Sales performance, pipeline, and conversion analytics.",
                    Icon = Icons.Material.Filled.Analytics,
                    CardColor = Color.Dark,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reports", Route = "/crm/reports", Icon = Icons.Material.Filled.Analytics, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "settings",
                    Title = "Settings",
                    Description = "CRM module configuration.",
                    Icon = Icons.Material.Filled.Settings,
                    ShowOnDashboard = false,
                    Actions = new()
                    {
                        new() { Label = "Settings", Route = "/crm/settings", Icon = Icons.Material.Filled.Settings, Kind = ModuleActionKind.Settings, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
