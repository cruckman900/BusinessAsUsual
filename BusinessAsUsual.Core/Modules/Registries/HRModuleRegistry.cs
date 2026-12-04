using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for HR module navigation, dashboard cards, and breadcrumb submodules.
    /// Replaces: Modules/HR/Index.razor's hardcoded card grid, the HR section of
    /// ModuleDiscoveryService.GetFallbackModules(), and services/HR/HR.Web/STANDARDIZED_BREADCRUMB_SUBMODULES.md.
    /// </summary>
    public static class HRModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "hr",
            Name = "HR",
            Icon = Icons.Material.Filled.People,
            Route = "/hr",
            Description = "Manage employees, onboarding, benefits, and more.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "employees",
                    Title = "Employees",
                    Description = "View and manage employee records, contact details, and employment history.",
                    Icon = Icons.Material.Filled.People,
                    StatKey = "TotalEmployees",
                    StatSuffix = "Active",
                    CardColor = Color.Primary,
                    CardButtonLabel = "View Employees",
                    Actions = new()
                    {
                        new() { Label = "All Employees", Route = "/hr/employees", Icon = Icons.Material.Filled.People, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Employee Directory", Route = "/hr/directory", Icon = Icons.Material.Filled.ContactPhone, Kind = ModuleActionKind.View },
                        new() { Label = "Add Employee", Route = "/hr/employees/new", Icon = Icons.Material.Filled.PersonAdd, Kind = ModuleActionKind.Create }
                    }
                },
                new()
                {
                    Key = "departments",
                    Title = "Departments",
                    Description = "Organize your company structure and departmental hierarchies.",
                    Icon = Icons.Material.Filled.AccountTree,
                    StatKey = "TotalDepartments",
                    StatSuffix = "Departments",
                    CardColor = Color.Success,
                    CardButtonLabel = "View Departments",
                    Actions = new()
                    {
                        new() { Label = "All Departments", Route = "/hr/departments", Icon = Icons.Material.Filled.AccountTree, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Add Department", Route = "/hr/departments/new", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create }
                    }
                },
                new()
                {
                    Key = "recruiting",
                    Title = "Recruiting",
                    Description = "Manage candidates, track applications, and schedule interviews.",
                    Icon = Icons.Material.Filled.PersonSearch,
                    StatKey = "ActiveApplicants",
                    StatSuffix = "Active",
                    CardColor = Color.Info,
                    CardButtonLabel = "Manage Recruiting \u2192",
                    Actions = new()
                    {
                        new() { Label = "Applicants", Route = "/hr/applicants", Icon = Icons.Material.Filled.PersonSearch, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Interviews", Route = "/hr/interviews", Icon = Icons.Material.Filled.Event, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "performance",
                    Title = "Performance",
                    Description = "Track reviews, goals, and employee performance metrics.",
                    Icon = Icons.Material.Filled.TrendingUp,
                    StatKey = "OverdueReviews",
                    StatSuffix = "Overdue",
                    CardColor = Color.Warning,
                    CardButtonLabel = "Manage Performance \u2192",
                    Actions = new()
                    {
                        new() { Label = "Reviews", Route = "/hr/reviews", Icon = Icons.Material.Filled.RateReview, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Goals", Route = "/hr/goals", Icon = Icons.Material.Filled.Flag, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "training",
                    Title = "Training",
                    Description = "Course catalog, certifications, and learning development.",
                    Icon = Icons.Material.Filled.School,
                    StatKey = "TotalCourses",
                    StatSuffix = "Courses",
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Training \u2192",
                    Actions = new()
                    {
                        new() { Label = "Courses", Route = "/hr/courses", Icon = Icons.Material.Filled.School, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Certifications", Route = "/hr/certifications", Icon = Icons.Material.Filled.WorkspacePremium, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "timekeeping",
                    Title = "Time & Attendance",
                    Description = "Track employee time, manage schedules, and handle time-off requests.",
                    Icon = Icons.Material.Filled.AccessTime,
                    StatKey = "PendingTimeOffRequests",
                    StatSuffix = "Pending",
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Manage Time \u2192",
                    Actions = new()
                    {
                        new() { Label = "Timesheets", Route = "/hr/timesheets", Icon = Icons.Material.Filled.AccessTime, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Approvals", Route = "/hr/approvals", Icon = Icons.Material.Filled.CheckCircle, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "hr-admin",
                    Title = "HR Administration",
                    Description = "Onboarding workflows and benefits administration.",
                    Icon = Icons.Material.Filled.AdminPanelSettings,
                    StatKey = "NewHiresLast30Days",
                    StatSuffix = "New Hires",
                    CardColor = Color.Info,
                    CardButtonLabel = "Manage HR Admin \u2192",
                    Actions = new()
                    {
                        new() { Label = "Onboarding", Route = "/hr/onboarding", Icon = Icons.Material.Filled.HowToReg, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Benefits", Route = "/hr/benefits", Icon = Icons.Material.Filled.CardGiftcard, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "compensation",
                    Title = "Compensation",
                    Description = "Manage salary history, raises, and compensation records.",
                    Icon = Icons.Material.Filled.AttachMoney,
                    StatKey = "TotalCompensationRecords",
                    StatSuffix = "Records",
                    CardColor = Color.Success,
                    CardButtonLabel = "Manage Compensation \u2192",
                    Actions = new()
                    {
                        new() { Label = "Compensation", Route = "/hr/compensation", Icon = Icons.Material.Filled.AttachMoney, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "analytics",
                    Title = "Workforce Analytics",
                    Description = "Headcount, turnover, diversity, and new-hire analytics.",
                    Icon = Icons.Material.Filled.Analytics,
                    StatKey = "TotalEmployees",
                    StatSuffix = "Headcount",
                    CardColor = Color.Secondary,
                    CardButtonLabel = "View Analytics \u2192",
                    Actions = new()
                    {
                        new() { Label = "Headcount", Route = "/hr/headcount", Icon = Icons.Material.Filled.Groups, Kind = ModuleActionKind.Report, PrimaryCardAction = true },
                        new() { Label = "Headcount Report", Route = "/hr/reports/headcount-detail", Icon = Icons.Material.Filled.Summarize, Kind = ModuleActionKind.Report },
                        new() { Label = "Turnover", Route = "/hr/turnover", Icon = Icons.Material.Filled.TrendingDown, Kind = ModuleActionKind.Report },
                        new() { Label = "Diversity", Route = "/hr/diversity", Icon = Icons.Material.Filled.Diversity3, Kind = ModuleActionKind.Report },
                        new() { Label = "New Hire Analytics", Route = "/hr/newhires", Icon = Icons.Material.Filled.PersonAddAlt, Kind = ModuleActionKind.Report },
                        new() { Label = "Org Chart", Route = "/hr/orgchart", Icon = Icons.Material.Filled.AccountTree, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "reports",
                    Title = "Reports & Analytics",
                    Description = "Comprehensive HR analytics, reports, and dashboards.",
                    Icon = Icons.Material.Filled.Assessment,
                    StatKey = "TotalReports",
                    StatSuffix = "Reports",
                    CardColor = Color.Dark,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reports", Route = "/hr/reports", Icon = Icons.Material.Filled.Assessment, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "settings",
                    Title = "Settings",
                    Description = "HR module configuration.",
                    Icon = Icons.Material.Filled.Settings,
                    ShowOnDashboard = false,
                    Actions = new()
                    {
                        new() { Label = "Settings", Route = "/hr/settings", Icon = Icons.Material.Filled.Settings, Kind = ModuleActionKind.Settings, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
