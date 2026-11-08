using BusinessAsUsual.Core.Modules.Registries;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Platform.Web.Components.Shared;

namespace Platform.Web.Components.Pages;

public partial class Home
{
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;

    private int TotalUsers = 0;
    private int ActiveUsers = 0;
    private int TotalRoles = 3;
    private int TotalPermissions = 8;

    /// <summary>
    /// Maps each PlatformModuleRegistry feature's StatKey to its live value, resolved once in
    /// OnInitializedAsync. The dashboard card loop looks up this dictionary by StatKey so new
    /// registry features automatically get a stat chip without any card markup changes.
    /// </summary>
    private readonly Dictionary<string, int> _statValues = new();

    private List<RecentActivityWidget.ActivityItem> _recentActivities = new();

    private List<PageBreadcrumb.BreadcrumbItem> _breadcrumbItems =
        ModuleBreadcrumbBuilder.Build(PlatformModuleRegistry.Definition);

    protected override async Task OnInitializedAsync()
    {
        // Mock data - will be replaced with actual API calls
        TotalUsers = 0;
        ActiveUsers = 0;
        TotalRoles = 3; // System roles seeded
        TotalPermissions = 8; // System permissions seeded

        _statValues["TotalUsers"] = TotalUsers;
        _statValues["TotalAuditEvents"] = 0;
        _statValues["UnreadNotifications"] = 7;
        _statValues["TotalReports"] = 0;
        _statValues["ActiveIntegrations"] = 0;
        _statValues["ActiveLanguages"] = 1;

        // Seed recent activity
        _recentActivities = new List<RecentActivityWidget.ActivityItem>
        {
            new() { Type = RecentActivityWidget.ActivityType.Created, User = "John Doe", Action = "created user", Target = "Jane Smith", Timestamp = DateTime.Now.AddMinutes(-5) },
            new() { Type = RecentActivityWidget.ActivityType.Updated, User = "Admin", Action = "updated role", Target = "Manager", Timestamp = DateTime.Now.AddMinutes(-12), Metadata = "High" },
            new() { Type = RecentActivityWidget.ActivityType.Login, User = "Alice Williams", Action = "logged in", Timestamp = DateTime.Now.AddMinutes(-25) },
            new() { Type = RecentActivityWidget.ActivityType.Deleted, User = "Bob Johnson", Action = "deleted user", Target = "Old Account", Timestamp = DateTime.Now.AddHours(-1) },
            new() { Type = RecentActivityWidget.ActivityType.Created, User = "System", Action = "created role", Target = "Auditor", Timestamp = DateTime.Now.AddHours(-2), Metadata = "Medium" },
            new() { Type = RecentActivityWidget.ActivityType.Export, User = "Charlie Brown", Action = "exported", Target = "User List", Timestamp = DateTime.Now.AddHours(-3) },
            new() { Type = RecentActivityWidget.ActivityType.Updated, User = "Admin", Action = "updated settings", Target = "Email Configuration", Timestamp = DateTime.Now.AddHours(-5) },
            new() { Type = RecentActivityWidget.ActivityType.Login, User = "Jane Smith", Action = "logged in", Timestamp = DateTime.Now.AddHours(-6) },
            new() { Type = RecentActivityWidget.ActivityType.Approved, User = "Manager", Action = "approved", Target = "Access Request", Timestamp = DateTime.Now.AddHours(-8), Metadata = "Approved" },
            new() { Type = RecentActivityWidget.ActivityType.Comment, User = "Developer", Action = "commented on", Target = "Feature Request #123", Timestamp = DateTime.Now.AddDays(-1) }
        };

        await Task.CompletedTask;
    }

    private void NavigateToAuditLog()
    {
        NavigationManager.NavigateTo("/platform/audit");
    }
}
