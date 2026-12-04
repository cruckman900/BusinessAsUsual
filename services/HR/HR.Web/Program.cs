using HR.Web.Components;
using HR.Application.Services;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using HR.Infrastructure.Repositories;
using HR.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using MudBlazor.Services;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Http;
using BusinessAsUsual.Shared.Auth;
using BusinessAsUsual.Shared.UI.Localization;
using HR.Web.Services;
using Platform.Infrastructure;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

// Add services to the container - using Blazor Server to match shell
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Localization infrastructure for HR.Web's own pages (HR.Web.Resources.SharedResources) as
// well as shared UI components (e.g. BusinessAsUsual.Shared.UI's CustomDataGrid, which injects
// IStringLocalizer<SharedUIResources>). Mirrors CRM.Web/Finance.Web's setup.
builder.Services.AddLocalization();

// Kept in sync with BusinessAsUsual.Web.Program.SupportedCultures and the LanguageSelector
// component's language list; used both for RequestLocalizationOptions and to validate incoming
// /culture/set requests below.
var hrSupportedCultureCodes = new[]
{
    "en-US", "en-GB", "es", "fr", "de", "it", "pt-BR", "ja", "zh-CN", "ko"
};

var hrSupportedCultures = hrSupportedCultureCodes.Select(c => new CultureInfo(c)).ToArray();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = hrSupportedCultures;
    options.SupportedUICultures = hrSupportedCultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    };
});

// Add MudBlazor services
builder.Services.AddMudServices();

// Override MudBlazor's built-in component strings (grid pager, filters, column menu, etc.)
// so they follow the explicitly selected UI culture (the .AspNetCore.Culture cookie) instead
// of whatever MudBlazor would otherwise default to.
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

// Database configuration - SQLite for demo persistence (default), SQL Server for production
builder.Services.AddHRDbContext(builder.Configuration);

// Register tenant context (scoped per request/circuit)
builder.Services.AddScoped<ITenantContext, TenantContext>();
// Singleton AsyncLocal-backed accessor so TenantPropagationHandler (constructed in an
// IHttpClientFactory-managed scope) can safely read the current request's tenant.
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register circuit handler to initialize tenant context
builder.Services.AddScoped<TenantContextCircuitHandler>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler>(sp => 
    sp.GetRequiredService<TenantContextCircuitHandler>());

// Singleton AsyncLocal-backed accessor for the Platform-issued JWT preserved in the shared auth
// cookie (access_token claim, set by the shell's /account/login). AccessTokenCircuitHandler
// re-asserts it on every circuit activity; BearerTokenPropagationHandler reads it to attach
// Authorization: Bearer to outgoing HrApi calls, satisfying HR.API's JWT fallback authorization
// policy. See docs/JWT_AUTHENTICATION.md.
builder.Services.AddSharedAccessTokenAccessor();
builder.Services.AddScoped<SharedAccessTokenCircuitHandler>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler>(sp =>
    sp.GetRequiredService<SharedAccessTokenCircuitHandler>());

// Register repositories
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IApplicantRepository, ApplicantRepository>();
builder.Services.AddScoped<IPerformanceReviewRepository, PerformanceReviewRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICompensationRepository, CompensationRepository>();
builder.Services.AddScoped<ITimeOffRequestRepository, TimeOffRequestRepository>();
builder.Services.AddScoped<IEmployeeDemographicsRepository, EmployeeDemographicsRepository>();

// Register services
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IApplicantService, ApplicantService>();
builder.Services.AddScoped<IPerformanceReviewService, PerformanceReviewService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ICompensationService, CompensationService>();
builder.Services.AddScoped<ITimeOffService, TimeOffService>();
builder.Services.AddScoped<IEmployeeDemographicsService, EmployeeDemographicsService>();

// Register Platform infrastructure (import services)
builder.Services.AddInfrastructure(builder.Configuration);

// Register HR tables for import functionality
ImportServiceExtensions.RegisterHRTablesForImport();

// Named HTTP client for the HR API so the Timesheets page can read live
// punch-based timesheets recorded by the time clock.
builder.Services.AddTransient<TenantPropagationHandler>();
builder.Services.AddTransient<BearerTokenPropagationHandler>();
var hrApiUrl = builder.Configuration["HrService:Url"] ?? "http://localhost:5041";
builder.Services.AddHttpClient("HrApi", client =>
{
    client.BaseAddress = new Uri(hrApiUrl);
}).AddHttpMessageHandler<TenantPropagationHandler>()
  .AddHttpMessageHandler<BearerTokenPropagationHandler>();

// CORS configuration for iframe embedding
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebShell", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5269",  // Main web shell
            "https://localhost:7229"  // Main web shell HTTPS
        )
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
    });
});

var app = builder.Build();

// Apply pending EF Core migrations (SQLite demo or SQL Server production) before seeding.
await app.Services.MigrateHRDatabaseAsync();

// Seed some sample data in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<HRDbContext>();
    await SeedSampleData(dbContext);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("AllowWebShell");

app.UseRouting();

app.UseRequestLocalization();
app.UseAntiforgery();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

// Culture-switching endpoint (mirrors BusinessAsUsual.Web.Program.MapCultureEndpoints). The
// culture cookie written here (CookieRequestCultureProvider.DefaultCookieName, no explicit
// Domain) is a host-only cookie, so it is automatically shared across all module hosts
// (CRM.Web, HR.Web, Finance.Web, etc.) running under the same hostname regardless of port,
// since cookie domain-matching ignores port per RFC 6265. This endpoint exists so HR.Web can
// also set/accept the culture directly if a user lands here without going through the host
// shell first.
app.MapGet("/culture/set", (string culture, string? returnUrl, HttpContext httpContext) =>
    SetHrCultureAndRedirect(httpContext, culture, returnUrl, hrSupportedCultureCodes));

app.MapPost("/culture/set", (
    [Microsoft.AspNetCore.Mvc.FromForm] string culture,
    [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
    HttpContext httpContext) => SetHrCultureAndRedirect(httpContext, culture, returnUrl, hrSupportedCultureCodes))
    .DisableAntiforgery();

Console.WriteLine("✓ HR Web UI ready on http://localhost:5002");

app.Run();

static IResult SetHrCultureAndRedirect(HttpContext httpContext, string culture, string? returnUrl, string[] supportedCultures)
{
    var safeCulture = supportedCultures.Contains(culture, StringComparer.OrdinalIgnoreCase)
        ? culture
        : "en-US";

    httpContext.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(safeCulture)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });

    var redirectTarget = !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/')
        ? returnUrl
        : "/";

    return Results.Redirect(redirectTarget);
}

#pragma warning disable CS0618 // Type or member is obsolete - intentionally using legacy fields for seed data
async Task SeedSampleData(HRDbContext context)
{
    // Default company ID for seed data (matches circuit handler)
    var defaultCompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    // Define stable Guid IDs for seed data
    var emp001 = Guid.Parse("00000001-0000-0000-0000-000000000001");
    var emp002 = Guid.Parse("00000002-0000-0000-0000-000000000002");
    var emp003 = Guid.Parse("00000003-0000-0000-0000-000000000003");
    var emp004 = Guid.Parse("00000004-0000-0000-0000-000000000004");
    var emp005 = Guid.Parse("00000005-0000-0000-0000-000000000005");
    var emp006 = Guid.Parse("00000006-0000-0000-0000-000000000006");
    var emp007 = Guid.Parse("00000007-0000-0000-0000-000000000007");

    var dept001 = Guid.Parse("10000001-0000-0000-0000-000000000001");
    var dept002 = Guid.Parse("10000002-0000-0000-0000-000000000002");
    var dept003 = Guid.Parse("10000003-0000-0000-0000-000000000003");
    var dept004 = Guid.Parse("10000004-0000-0000-0000-000000000004");
    var dept005 = Guid.Parse("10000005-0000-0000-0000-000000000005");
    var dept006 = Guid.Parse("10000006-0000-0000-0000-000000000006");
    var dept007 = Guid.Parse("10000007-0000-0000-0000-000000000007");

    // Clear existing data if needed (for development/testing)
    if (await context.Employees.AnyAsync() || await context.Departments.AnyAsync())
    {
        return; // Skip seeding if data exists
    }

    // Step 1: Create Employees (without department assignments yet)
    var employees = new[]
    {
        new HR.Domain.Entities.Employee
        {
            Id = emp001,
            CompanyId = defaultCompanyId,
            FirstName = "John",
            LastName = "Smith",
            Email = "john.smith@company.com",
            PersonalEmail = "jsmith@email.com",
            PhoneNumber = "555-0101",
            DateOfBirth = new DateTime(1985, 3, 15),
            Department = "Engineering",  // Legacy field
            JobTitle = "Senior Software Engineer",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddYears(-2),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Seattle Office",
            SalaryGrade = "L4",
            AddressLine1 = "123 Tech Street",
            City = "Seattle",
            State = "WA",
            PostalCode = "98101",
            Country = "USA",
            EmergencyContactName = "Jane Smith",
            EmergencyContactPhone = "555-0199",
            EmergencyContactRelationship = "Spouse"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp002,
            FirstName = "Sarah",
            LastName = "Johnson",
            Email = "sarah.johnson@company.com",
            PersonalEmail = "sjohnson@email.com",
            PhoneNumber = "555-0102",
            DateOfBirth = new DateTime(1988, 7, 22),
            Department = "Sales",  // Legacy field
            JobTitle = "Sales Manager",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddYears(-1).AddMonths(-6),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Seattle Office",
            SalaryGrade = "M2",
            AddressLine1 = "456 Market Ave",
            City = "Seattle",
            State = "WA",
            PostalCode = "98102",
            Country = "USA",
            EmergencyContactName = "Mike Johnson",
            EmergencyContactPhone = "555-0198",
            EmergencyContactRelationship = "Sibling"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp003,
            FirstName = "Michael",
            LastName = "Williams",
            Email = "michael.williams@company.com",
            PhoneNumber = "555-0103",
            DateOfBirth = new DateTime(1982, 11, 5),
            Department = "Marketing",  // Legacy field
            JobTitle = "Marketing Director",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddMonths(-6),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Remote",
            SalaryGrade = "M3",
            City = "Portland",
            State = "OR",
            Country = "USA"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp004,
            FirstName = "Emily",
            LastName = "Davis",
            Email = "emily.davis@company.com",
            PhoneNumber = "555-0104",
            DateOfBirth = new DateTime(1990, 1, 18),
            Department = "Human Resources",  // Legacy field
            JobTitle = "HR Specialist",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddYears(-3),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Seattle Office",
            SalaryGrade = "L3",
            City = "Seattle",
            State = "WA",
            Country = "USA"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp005,
            FirstName = "David",
            LastName = "Martinez",
            Email = "david.martinez@company.com",
            PhoneNumber = "555-0105",
            DateOfBirth = new DateTime(1987, 9, 30),
            Department = "Finance",  // Legacy field
            JobTitle = "Financial Analyst",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddMonths(-9),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Seattle Office",
            SalaryGrade = "L4",
            City = "Seattle",
            State = "WA",
            Country = "USA"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp006,
            FirstName = "Lisa",
            LastName = "Anderson",
            Email = "lisa.anderson@company.com",
            PhoneNumber = "555-0106",
            DateOfBirth = new DateTime(1984, 4, 12),
            Department = "Engineering",  // Legacy field
            JobTitle = "Engineering Manager",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddYears(-4),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Seattle Office",
            SalaryGrade = "M2",
            City = "Seattle",
            State = "WA",
            Country = "USA"
        },
        new HR.Domain.Entities.Employee
        {
            Id = emp007,
            FirstName = "Robert",
            LastName = "Taylor",
            Email = "robert.taylor@company.com",
            PhoneNumber = "555-0107",
            DateOfBirth = new DateTime(1992, 6, 8),
            Department = "Sales",  // Legacy field
            JobTitle = "Account Executive",
            EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
            HireDate = DateTime.Now.AddMonths(-3),
            Status = HR.Domain.Entities.EmploymentStatus.Active,
            WorkLocation = "Remote",
            SalaryGrade = "L2",
            City = "Austin",
            State = "TX",
            Country = "USA"
        }
    };

    // Set manager relationships
    employees[0].ManagerId = emp006;  // John reports to Lisa (Engineering Manager)
    employees[1].ManagerId = null;       // Sarah is a manager
    employees[2].ManagerId = null;       // Michael is a director
    employees[3].ManagerId = null;       // Emily is independent
    employees[4].ManagerId = null;       // David is independent
    employees[5].ManagerId = null;       // Lisa is a manager
    employees[6].ManagerId = emp002;  // Robert reports to Sarah (Sales Manager)

    // Set CompanyId for all employees
    foreach (var emp in employees)
    {
        emp.CompanyId = defaultCompanyId;
    }

    context.Employees.AddRange(employees);
    await context.SaveChangesAsync();

    // Step 2: Create Departments
    var departments = new[]
    {
        new HR.Domain.Entities.Department
        {
            Id = dept001,
            Name = "Engineering",
            Description = "Software development and technical operations",
            Code = "ENG",
            Location = "Seattle Office",
            CostCenter = "CC-1000",
            IsActive = true,
            ManagerEmployeeId = emp006  // Lisa Anderson - legacy field
            // Note: EmployeeCount is now calculated dynamically from EmployeeDepartments
        },
        new HR.Domain.Entities.Department
        {
            Id = dept002,
            Name = "Sales",
            Description = "Customer acquisition and account management",
            Code = "SAL",
            Location = "Seattle Office",
            CostCenter = "CC-2000",
            IsActive = true,
            ManagerEmployeeId = emp002  // Sarah Johnson - legacy field
            // Note: EmployeeCount is now calculated dynamically
        },
        new HR.Domain.Entities.Department
        {
            Id = dept003,
            Name = "Marketing",
            Description = "Brand management and promotional campaigns",
            Code = "MKT",
            Location = "Remote",
            CostCenter = "CC-3000",
            IsActive = true,
            ManagerEmployeeId = emp003  // Michael Williams - legacy field
            // Note: EmployeeCount is now calculated dynamically
        },
        new HR.Domain.Entities.Department
        {
            Id = dept004,
            Name = "Human Resources",
            Description = "Employee relations and talent management",
            Code = "HR",
            Location = "Seattle Office",
            CostCenter = "CC-4000",
            IsActive = true,
            ManagerEmployeeId = emp004  // Emily Davis - legacy field
            // Note: EmployeeCount is now calculated dynamically
        },
        new HR.Domain.Entities.Department
        {
            Id = dept005,
            Name = "Finance",
            Description = "Financial planning and accounting",
            Code = "FIN",
            Location = "Seattle Office",
            CostCenter = "CC-5000",
            IsActive = true,
            ManagerEmployeeId = emp005  // David Martinez - legacy field
            // Note: EmployeeCount is now calculated dynamically
        },
        new HR.Domain.Entities.Department
        {
            Id = dept006,
            Name = "Engineering - Frontend Team",
            Description = "Frontend development specialists",
            Code = "ENG-FE",
            Location = "Seattle Office",
            CostCenter = "CC-1100",
            ParentDepartmentId = dept001,  // Sub-department of Engineering
            IsActive = true
        },
        new HR.Domain.Entities.Department
        {
            Id = dept007,
            Name = "Engineering - Backend Team",
            Description = "Backend and infrastructure development",
            Code = "ENG-BE",
            Location = "Seattle Office",
            CostCenter = "CC-1200",
            ParentDepartmentId = dept001,  // Sub-department of Engineering
            IsActive = true
        }
    };

    // Set CompanyId for all departments
    foreach (var dept in departments)
    {
        dept.CompanyId = defaultCompanyId;
    }

    context.Departments.AddRange(departments);
    await context.SaveChangesAsync();

    // Step 3: Create Employee-Department relationships (many-to-many)
    var employeeDepartments = new[]
    {
        // John - Engineering (primary) + Frontend Team
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp001, DepartmentId = dept001, IsPrimary = true, AllocationPercentage = 70, JoinedDate = DateTime.Now.AddYears(-2) },
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp001, DepartmentId = dept006, IsPrimary = false, AllocationPercentage = 30, JoinedDate = DateTime.Now.AddYears(-1) },

        // Sarah - Sales (primary)
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp002, DepartmentId = dept002, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-1).AddMonths(-6) },

        // Michael - Marketing (primary) + occasional Engineering collaboration
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp003, DepartmentId = dept003, IsPrimary = true, AllocationPercentage = 90, JoinedDate = DateTime.Now.AddMonths(-6) },
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp003, DepartmentId = dept001, IsPrimary = false, AllocationPercentage = 10, JoinedDate = DateTime.Now.AddMonths(-3) },

        // Emily - HR (primary)
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp004, DepartmentId = dept004, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-3) },

        // David - Finance (primary)
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp005, DepartmentId = dept005, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddMonths(-9) },

        // Lisa - Engineering (primary)
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp006, DepartmentId = dept001, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-4) },

        // Robert - Sales (primary)
        new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp007, DepartmentId = dept002, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddMonths(-3) }
    };

    // Set CompanyId for all employee-department relationships
    foreach (var ed in employeeDepartments)
    {
        ed.CompanyId = defaultCompanyId;
    }

    context.EmployeeDepartments.AddRange(employeeDepartments);
    await context.SaveChangesAsync();

    // Step 4: Create Department-Manager relationships (many-to-many)
    var departmentManagers = new[]
    {
        // Engineering has Lisa as primary manager + John as team lead
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept001, ManagerId = emp006, ManagerRole = "Engineering Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-4) },
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept001, ManagerId = emp001, ManagerRole = "Tech Lead", IsPrimary = false, StartDate = DateTime.Now.AddYears(-1) },

        // Sales has Sarah as primary manager
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept002, ManagerId = emp002, ManagerRole = "Sales Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-1).AddMonths(-6) },

        // Marketing has Michael as director
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept003, ManagerId = emp003, ManagerRole = "Marketing Director", IsPrimary = true, StartDate = DateTime.Now.AddMonths(-6) },

        // HR has Emily
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept004, ManagerId = emp004, ManagerRole = "HR Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-3) },

        // Finance has David
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept005, ManagerId = emp005, ManagerRole = "Finance Manager", IsPrimary = true, StartDate = DateTime.Now.AddMonths(-9) },

        // Frontend Team has John as lead
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept006, ManagerId = emp001, ManagerRole = "Frontend Team Lead", IsPrimary = true, StartDate = DateTime.Now.AddYears(-1) },

        // Backend Team has Lisa overseeing
        new HR.Domain.Entities.DepartmentManager { DepartmentId = dept007, ManagerId = emp006, ManagerRole = "Backend Team Supervisor", IsPrimary = true, StartDate = DateTime.Now.AddYears(-2) }
    };

    // Set CompanyId for all department managers
    foreach (var dm in departmentManagers)
    {
        dm.CompanyId = defaultCompanyId;
    }

    context.DepartmentManagers.AddRange(departmentManagers);
    await context.SaveChangesAsync();

    // Step 5: Seed Applicants (Recruiting)
    var applicants = new[]
    {
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Alex Johnson", Email = "alex.johnson@example.com", Position = "Software Engineer", Status = HR.Domain.Entities.ApplicantStatus.Interview, AppliedDate = DateTime.Now.AddDays(-10), Experience = "3 years", Phone = "555-0201", Resume = "alex_johnson_resume.pdf" },
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Maria Garcia", Email = "maria.garcia@example.com", Position = "Product Manager", Status = HR.Domain.Entities.ApplicantStatus.Screening, AppliedDate = DateTime.Now.AddDays(-6), Experience = "5 years", Phone = "555-0202", Resume = "maria_garcia_resume.pdf" },
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "James Lee", Email = "james.lee@example.com", Position = "UX Designer", Status = HR.Domain.Entities.ApplicantStatus.Applied, AppliedDate = DateTime.Now.AddDays(-2), Experience = "2 years", Phone = "555-0203", Resume = "james_lee_resume.pdf" },
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Priya Patel", Email = "priya.patel@example.com", Position = "Data Analyst", Status = HR.Domain.Entities.ApplicantStatus.Offer, AppliedDate = DateTime.Now.AddDays(-20), Experience = "4 years", Phone = "555-0204", Resume = "priya_patel_resume.pdf" },
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Chris Anderson", Email = "chris.anderson@example.com", Position = "QA Engineer", Status = HR.Domain.Entities.ApplicantStatus.Hired, AppliedDate = DateTime.Now.AddDays(-30), Experience = "6 years", Phone = "555-0205", Resume = "chris_anderson_resume.pdf" },
        new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Sofia Rossi", Email = "sofia.rossi@example.com", Position = "Software Engineer", Status = HR.Domain.Entities.ApplicantStatus.Rejected, AppliedDate = DateTime.Now.AddDays(-15), Experience = "1 year", Phone = "555-0206", Resume = "sofia_rossi_resume.pdf" }
    };
    foreach (var applicant in applicants)
    {
        applicant.CompanyId = defaultCompanyId;
    }
    context.Applicants.AddRange(applicants);
    await context.SaveChangesAsync();

    // Step 6: Seed Performance Reviews
    var performanceReviews = new[]
    {
        new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp001, ReviewerName = "Lisa Chen", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(15), Status = HR.Domain.Entities.PerformanceReviewStatus.InProgress, Notes = "On track" },
        new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp002, ReviewerName = "Sarah Sales Lead", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(-5), Status = HR.Domain.Entities.PerformanceReviewStatus.Overdue, Notes = "Needs scheduling" },
        new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp003, ReviewerName = "Michael Director", ReviewCycle = "2025 Mid-Year", DueDate = DateTime.Now.AddDays(30), Status = HR.Domain.Entities.PerformanceReviewStatus.NotStarted, Notes = string.Empty },
        new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp004, ReviewerName = "Emily HR Manager", ReviewCycle = "2024 Annual", DueDate = DateTime.Now.AddDays(-60), CompletedDate = DateTime.Now.AddDays(-55), Status = HR.Domain.Entities.PerformanceReviewStatus.Completed, OverallRating = 4, Notes = "Strong performance" },
        new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp006, ReviewerName = "Lisa Chen", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(45), Status = HR.Domain.Entities.PerformanceReviewStatus.NotStarted, Notes = string.Empty }
    };
    foreach (var review in performanceReviews)
    {
        review.CompanyId = defaultCompanyId;
    }
    context.PerformanceReviews.AddRange(performanceReviews);
    await context.SaveChangesAsync();

    // Step 7: Seed Courses (Training)
    var courses = new[]
    {
        new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Leadership Fundamentals", Category = "Leadership", Instructor = "Jane Cooper", Duration = "4 weeks", Format = "Online", EnrolledCount = 24, Capacity = 30, CompletionRate = 78, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Core leadership skills for new managers." },
        new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Advanced C# Programming", Category = "Technical", Instructor = "Robert Fox", Duration = "6 weeks", Format = "Hybrid", EnrolledCount = 18, Capacity = 20, CompletionRate = 92, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Deep dive into modern C# features." },
        new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Workplace Safety", Category = "Compliance", Instructor = "Wade Warren", Duration = "1 week", Format = "In-person", EnrolledCount = 45, Capacity = 50, CompletionRate = 100, Status = HR.Domain.Entities.CourseStatus.Completed, Description = "Mandatory safety training." },
        new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Diversity & Inclusion", Category = "Culture", Instructor = "Esther Howard", Duration = "2 weeks", Format = "Online", EnrolledCount = 12, Capacity = 40, CompletionRate = 40, Status = HR.Domain.Entities.CourseStatus.Upcoming, Description = "Building an inclusive workplace culture." },
        new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Sales Negotiation Tactics", Category = "Sales", Instructor = "Cameron Williamson", Duration = "3 weeks", Format = "Online", EnrolledCount = 15, Capacity = 25, CompletionRate = 60, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Techniques for closing complex deals." }
    };
    foreach (var course in courses)
    {
        course.CompanyId = defaultCompanyId;
    }
    context.Courses.AddRange(courses);
    await context.SaveChangesAsync();

    // Step 8: Seed Compensation Records
    var compensationRecords = new[]
    {
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp001, AnnualSalary = 95000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-2), IsCurrent = false },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp001, AnnualSalary = 102000, ChangeType = HR.Domain.Entities.CompensationChangeType.MeritIncrease, Reason = "Annual review", EffectiveDate = DateTime.Now.AddYears(-1), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp002, AnnualSalary = 78000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-1).AddMonths(-6), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp003, AnnualSalary = 88000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-6), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp004, AnnualSalary = 85000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-3), IsCurrent = false },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp004, AnnualSalary = 92000, ChangeType = HR.Domain.Entities.CompensationChangeType.Promotion, Reason = "Promoted to HR Manager", EffectiveDate = DateTime.Now.AddYears(-1), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp005, AnnualSalary = 91000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-9), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp006, AnnualSalary = 118000, ChangeType = HR.Domain.Entities.CompensationChangeType.MarketAdjustment, Reason = "Market rate adjustment", EffectiveDate = DateTime.Now.AddMonths(-4), IsCurrent = true },
        new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp007, AnnualSalary = 72000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-3), IsCurrent = true }
    };
    foreach (var record in compensationRecords)
    {
        record.CompanyId = defaultCompanyId;
    }
    context.CompensationRecords.AddRange(compensationRecords);
    await context.SaveChangesAsync();

    // Step 9: Seed Time Off Requests
    var timeOffRequests = new[]
    {
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp001, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(10), EndDate = DateTime.Now.AddDays(14), Hours = 32, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-5), DecisionDate = DateTime.Now.AddDays(-4), AnnualBalanceHours = 120 },
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp002, Type = HR.Domain.Entities.TimeOffType.Sick, StartDate = DateTime.Now.AddDays(-2), EndDate = DateTime.Now.AddDays(-1), Hours = 16, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-3), DecisionDate = DateTime.Now.AddDays(-3), AnnualBalanceHours = 64 },
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp003, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(20), EndDate = DateTime.Now.AddDays(25), Hours = 40, Status = HR.Domain.Entities.TimeOffStatus.Pending, RequestedDate = DateTime.Now.AddDays(-1), AnnualBalanceHours = 96 },
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp004, Type = HR.Domain.Entities.TimeOffType.Personal, StartDate = DateTime.Now.AddDays(3), EndDate = DateTime.Now.AddDays(3), Hours = 8, Status = HR.Domain.Entities.TimeOffStatus.Pending, RequestedDate = DateTime.Now, AnnualBalanceHours = 80 },
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp006, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(-15), EndDate = DateTime.Now.AddDays(-10), Hours = 40, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-20), DecisionDate = DateTime.Now.AddDays(-19), AnnualBalanceHours = 104 },
        new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp007, Type = HR.Domain.Entities.TimeOffType.Unpaid, StartDate = DateTime.Now.AddDays(30), EndDate = DateTime.Now.AddDays(32), Hours = 24, Status = HR.Domain.Entities.TimeOffStatus.Denied, RequestedDate = DateTime.Now.AddDays(-2), DecisionDate = DateTime.Now.AddDays(-1), AnnualBalanceHours = 40 }
    };
    foreach (var request in timeOffRequests)
    {
        request.CompanyId = defaultCompanyId;
    }
    context.TimeOffRequests.AddRange(timeOffRequests);
    await context.SaveChangesAsync();

    // Step 10: Seed Employee Demographics (aggregate-only reporting data)
    var demographics = new[]
    {
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp001, Gender = "Male", EthnicityGroup = "White", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = false, HasDisability = false },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp002, Gender = "Female", EthnicityGroup = "Hispanic or Latino", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp003, Gender = "Male", EthnicityGroup = "Asian", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = true, HasDisability = false },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp004, Gender = "Female", EthnicityGroup = "Black or African American", AgeRangeMin = 45, AgeRangeMax = 54, IsVeteran = false, HasDisability = false },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp005, Gender = "Male", EthnicityGroup = "White", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = true },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp006, Gender = "Female", EthnicityGroup = "Asian", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false },
        new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp007, Gender = "Non-binary", EthnicityGroup = "White", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = false, HasDisability = false }
    };
    foreach (var demo in demographics)
    {
        demo.CompanyId = defaultCompanyId;
    }
    context.EmployeeDemographics.AddRange(demographics);
    await context.SaveChangesAsync();

    Console.WriteLine("✓ Seeded comprehensive HR data:");
    Console.WriteLine("  - 7 employees with full details");
    Console.WriteLine("  - 7 departments (5 main + 2 sub-departments/pods)");
    Console.WriteLine("  - Multiple managers per department");
    Console.WriteLine("  - Employees in multiple departments");
    Console.WriteLine("  - Department hierarchy (Engineering with Frontend/Backend teams)");
    Console.WriteLine("  - 6 recruiting applicants");
    Console.WriteLine("  - 5 performance reviews");
    Console.WriteLine("  - 5 training courses");
    Console.WriteLine("  - 8 compensation records");
    Console.WriteLine("  - 6 time off requests");
    Console.WriteLine("  - 7 employee demographics records");
}
#pragma warning restore CS0618
