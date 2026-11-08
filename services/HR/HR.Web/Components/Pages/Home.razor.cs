using BusinessAsUsual.Core.Modules.Registries;
using HR.Application.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Platform.Web.Components.Shared;
using Platform.Web.Services;

namespace HR.Web.Components.Pages;

public partial class Home
{
    [Inject] public IJSRuntime JS { get; set; } = default!;
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] public IDialogService DialogService { get; set; } = default!;
    [Inject] public ToastService Toast { get; set; } = default!;
    [Inject] public IEmployeeService EmployeeService { get; set; } = default!;
    [Inject] public IDepartmentService DepartmentService { get; set; } = default!;
    [Inject] public IApplicantService ApplicantService { get; set; } = default!;
    [Inject] public IPerformanceReviewService ReviewService { get; set; } = default!;
    [Inject] public ICourseService CourseServiceClient { get; set; } = default!;
    [Inject] public ITimeOffService TimeOffService { get; set; } = default!;
    [Inject] public ICompensationService CompensationService { get; set; } = default!;

    private int _totalEmployees;
    private int _totalDepartments;
    private int _activeApplicants;
    private int _overdueReviews;
    private int _totalCourses;
    private int _pendingTimeOffRequests;
    private int _newHiresLast30Days;
    private int _totalCompensationRecords;
    private const int _totalReports = 11;

    /// <summary>
    /// Maps each HRModuleRegistry feature's StatKey to its live value, resolved once in
    /// OnInitializedAsync. The dashboard card loop looks up this dictionary by StatKey so new
    /// registry features automatically get a stat chip without any card markup changes.
    /// </summary>
    private readonly Dictionary<string, int> _statValues = new();

    private List<PageBreadcrumb.BreadcrumbItem> _breadcrumbItems =
        ModuleBreadcrumbBuilder.Build(HRModuleRegistry.Definition);

    protected override async Task OnInitializedAsync()
    {
        var employees = await EmployeeService.GetAllEmployeesAsync();
        _totalEmployees = employees.Count();

        var departments = await DepartmentService.GetAllDepartmentsAsync();
        _totalDepartments = departments.Count();

        var applicants = await ApplicantService.GetAllApplicantsAsync();
        _activeApplicants = applicants.Count(a => a.Status != "Hired" && a.Status != "Rejected");

        var reviews = await ReviewService.GetAllReviewsAsync();
        _overdueReviews = reviews.Count(r => r.Status == "Overdue");

        var courses = await CourseServiceClient.GetAllCoursesAsync();
        _totalCourses = courses.Count();

        var timeOffRequests = await TimeOffService.GetAllRequestsAsync();
        _pendingTimeOffRequests = timeOffRequests.Count(r => r.Status == "Pending");

        var cutoff = DateTime.UtcNow.AddDays(-30);
        _newHiresLast30Days = employees.Count(e => e.HireDate >= cutoff);

        var compensationRecords = await CompensationService.GetAllRecordsAsync();
        _totalCompensationRecords = compensationRecords.Count();

        _statValues["TotalEmployees"] = _totalEmployees;
        _statValues["TotalDepartments"] = _totalDepartments;
        _statValues["ActiveApplicants"] = _activeApplicants;
        _statValues["OverdueReviews"] = _overdueReviews;
        _statValues["TotalCourses"] = _totalCourses;
        _statValues["PendingTimeOffRequests"] = _pendingTimeOffRequests;
        _statValues["NewHiresLast30Days"] = _newHiresLast30Days;
        _statValues["TotalCompensationRecords"] = _totalCompensationRecords;
        _statValues["TotalReports"] = _totalReports;
    }

    private async Task HandleKeyboardShortcut(string shortcut)
    {
        switch (shortcut)
        {
            case "g-d":
                Navigation.NavigateTo("/dashboard");
                break;
            case "g-e":
                Navigation.NavigateTo("/hr/employees");
                break;
            case "g-r":
                Navigation.NavigateTo("/hr/recruiting-hub");
                break;
            case "g-p":
                Navigation.NavigateTo("/hr/performance-hub");
                break;
            case "g-t":
                Navigation.NavigateTo("/hr/training-hub");
                break;
            case "question":
                await DialogService.ShowAsync<KeyboardShortcutsDialog>("Keyboard Shortcuts");
                break;
        }
    }
}
