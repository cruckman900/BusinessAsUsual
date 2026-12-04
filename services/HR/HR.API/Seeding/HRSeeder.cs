using BusinessAsUsual.Infrastructure.SeedData;
using HR.Domain.Entities;
using HR.Infrastructure.Persistence;

namespace HR.API.Seeding;

/// <summary>
/// Dev/demo-only in-memory seed data for the HR module. Deliberately kept out of
/// Program.cs so the host bootstrap file stays small and readable; this class is the
/// single place to look when the demo dataset needs to change.
/// Follows the same instantiable-seeder shape as Services.Infrastructure.Seeding.DataSeeder,
/// Sales.API.Seeding.SalesSeeder, and Inventory.API.Seeding.InventorySeeder so every module's
/// Program.cs wires up seeding the same way: `new {Module}Seeder(...).SeedAsync()`.
/// </summary>
public class HRSeeder : IModuleSeeder<HRDbContext>
{
    private readonly HRDbContext _context;

    public HRSeeder(HRDbContext context)
    {
        _context = context;
    }

    // Explicit IModuleSeeder<HRDbContext> implementation: this seeder is constructed with its
    // DbContext up front, so the interface's context parameter is only honored here for
    // contract compliance/testability; the constructor-provided context remains the source
    // of truth. Callers should normally use the parameterless SeedAsync() below.
    Task IModuleSeeder<HRDbContext>.SeedAsync(HRDbContext context) => SeedAsync();

    /// <summary>
    /// Ensures the dedicated Employee record for the seeded Platform demo admin user
    /// (admin@businessasusual.com, Platform.Domain.Entities.User.Id =
    /// 99999999-9999-9999-9999-999999999999) exists, so the admin login has a real HR
    /// identity to punch time-clock entries under instead of a placeholder string.
    /// Platform.Infrastructure's LinkAdminUserToEmployee migration sets that User's
    /// EmployeeId to this exact Guid so the "employee_id" auth cookie claim (see
    /// SharedAuthDefaults.EmployeeIdClaimType) resolves to this employee.
    /// Idempotent: safe to call whether or not the rest of the demo dataset has been
    /// seeded, so pre-existing databases created before this record was introduced
    /// still get it reconciled on startup.
    /// </summary>
    private static async Task EnsureAdminEmployeeAsync(HRDbContext context, bool saveChanges = true)
    {
        var adminEmployeeId = Guid.Parse("00000000-0000-0000-0000-00000000ad00");
        var exists = await context.Employees.FindAsync(adminEmployeeId) is not null;
        if (exists)
        {
            return;
        }

        context.Employees.Add(new Employee
        {
            Id = adminEmployeeId,
            CompanyId = DemoTenant.CompanyId,
            FirstName = "Admin",
            LastName = "User",
            Email = "admin@businessasusual.com",
            JobTitle = "Administrator",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-1),
            WorkLocation = "Business City, CA",
            SalaryGrade = "Executive",
            CreatedAt = DateTime.UtcNow
        });

        if (saveChanges)
        {
            await context.SaveChangesAsync();
        }
    }

    public async Task SeedAsync()
    {
        var context = _context;
        if (context.Employees.Any())
        {
            // Already seeded. Still reconcile the dedicated admin Employee below,
            // since it was introduced after the initial demo dataset shipped and
            // existing databases won't otherwise pick it up on restart.
            await EnsureAdminEmployeeAsync(context);
            return;
        }

        var demoCompanyId = DemoTenant.CompanyId;

        // === DEPARTMENTS ===
        var engineeringId = Guid.NewGuid();
        var salesId = Guid.NewGuid();
        var hrId = Guid.NewGuid();
        var financeId = Guid.NewGuid();
        var supportId = Guid.NewGuid(); // sub-department of Engineering

        var engineering = new Department
        {
            Id = engineeringId,
            CompanyId = demoCompanyId,
            Name = "Engineering",
            Description = "Product engineering and software development",
            Code = "ENG",
            Location = "Business City, CA",
            CostCenter = "CC-100",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var sales = new Department
        {
            Id = salesId,
            CompanyId = demoCompanyId,
            Name = "Sales",
            Description = "Sales and business development",
            Code = "SALES",
            Location = "Business City, CA",
            CostCenter = "CC-200",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var hr = new Department
        {
            Id = hrId,
            CompanyId = demoCompanyId,
            Name = "Human Resources",
            Description = "People operations, hiring, and employee relations",
            Code = "HR",
            Location = "Business City, CA",
            CostCenter = "CC-300",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var finance = new Department
        {
            Id = financeId,
            CompanyId = demoCompanyId,
            Name = "Finance",
            Description = "Accounting, payroll, and financial planning",
            Code = "FIN",
            Location = "Business City, CA",
            CostCenter = "CC-400",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var support = new Department
        {
            Id = supportId,
            CompanyId = demoCompanyId,
            Name = "Customer Support",
            Description = "Technical support and customer success",
            Code = "ENG-SUP",
            Location = "Remote",
            CostCenter = "CC-110",
            ParentDepartmentId = engineeringId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        context.Departments.AddRange(engineering, sales, hr, finance, support);

        // Dedicated Employee record for the seeded Platform demo admin user
        // (admin@businessasusual.com, Platform.Domain.Entities.User.Id =
        // 99999999-9999-9999-9999-999999999999), so the admin login has a real HR
        // identity to punch time-clock entries under instead of a placeholder string.
        // Platform.Infrastructure's AddAdminEmployeeLink migration sets that User's
        // EmployeeId to this exact Guid so the "employee_id" auth cookie claim (see
        // SharedAuthDefaults.EmployeeIdClaimType) resolves to this employee.
        await EnsureAdminEmployeeAsync(context, saveChanges: false);

        // === EMPLOYEES ===
        var ceoId = Guid.NewGuid();
        var engManagerId = Guid.NewGuid();
        var dev1Id = Guid.NewGuid();
        var dev2Id = Guid.NewGuid();
        var salesManagerId = Guid.NewGuid();
        var salesRepId = Guid.NewGuid();
        var hrManagerId = Guid.NewGuid();
        var financeManagerId = Guid.NewGuid();
        var supportRepId = Guid.NewGuid();

        var ceo = new Employee
        {
            Id = ceoId,
            CompanyId = demoCompanyId,
            FirstName = "Alexandra",
            LastName = "Reyes",
            Email = "alexandra.reyes@businessasusual.demo",
            JobTitle = "Chief Executive Officer",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-6),
            WorkLocation = "Business City, CA",
            SalaryGrade = "Executive",
            CreatedAt = DateTime.UtcNow
        };

        var engManager = new Employee
        {
            Id = engManagerId,
            CompanyId = demoCompanyId,
            FirstName = "Marcus",
            LastName = "Chen",
            Email = "marcus.chen@businessasusual.demo",
            JobTitle = "Engineering Manager",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-4),
            WorkLocation = "Business City, CA",
            ManagerId = ceoId,
            SalaryGrade = "L6",
            CreatedAt = DateTime.UtcNow
        };

        var dev1 = new Employee
        {
            Id = dev1Id,
            CompanyId = demoCompanyId,
            FirstName = "Priya",
            LastName = "Patel",
            Email = "priya.patel@businessasusual.demo",
            JobTitle = "Senior Software Engineer",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-3),
            WorkLocation = "Remote",
            ManagerId = engManagerId,
            SalaryGrade = "L5",
            CreatedAt = DateTime.UtcNow
        };

        var dev2 = new Employee
        {
            Id = dev2Id,
            CompanyId = demoCompanyId,
            FirstName = "Jordan",
            LastName = "Lee",
            Email = "jordan.lee@businessasusual.demo",
            JobTitle = "Software Engineer",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-1),
            WorkLocation = "Remote",
            ManagerId = engManagerId,
            SalaryGrade = "L3",
            CreatedAt = DateTime.UtcNow
        };

        var salesManager = new Employee
        {
            Id = salesManagerId,
            CompanyId = demoCompanyId,
            FirstName = "Diana",
            LastName = "Okafor",
            Email = "diana.okafor@businessasusual.demo",
            JobTitle = "Sales Manager",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-5),
            WorkLocation = "Business City, CA",
            ManagerId = ceoId,
            SalaryGrade = "L6",
            CreatedAt = DateTime.UtcNow
        };

        var salesRep = new Employee
        {
            Id = salesRepId,
            CompanyId = demoCompanyId,
            FirstName = "Tyler",
            LastName = "Brooks",
            Email = "tyler.brooks@businessasusual.demo",
            JobTitle = "Account Executive",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddMonths(-8),
            WorkLocation = "Business City, CA",
            ManagerId = salesManagerId,
            SalaryGrade = "L3",
            CreatedAt = DateTime.UtcNow
        };

        var hrManager = new Employee
        {
            Id = hrManagerId,
            CompanyId = demoCompanyId,
            FirstName = "Samuel",
            LastName = "Ibrahim",
            Email = "samuel.ibrahim@businessasusual.demo",
            JobTitle = "HR Manager",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-4),
            WorkLocation = "Business City, CA",
            ManagerId = ceoId,
            SalaryGrade = "L5",
            CreatedAt = DateTime.UtcNow
        };

        var financeManager = new Employee
        {
            Id = financeManagerId,
            CompanyId = demoCompanyId,
            FirstName = "Grace",
            LastName = "Kim",
            Email = "grace.kim@businessasusual.demo",
            JobTitle = "Finance Manager",
            EmploymentType = EmploymentType.FullTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddYears(-3),
            WorkLocation = "Business City, CA",
            ManagerId = ceoId,
            SalaryGrade = "L5",
            CreatedAt = DateTime.UtcNow
        };

        var supportRep = new Employee
        {
            Id = supportRepId,
            CompanyId = demoCompanyId,
            FirstName = "Noah",
            LastName = "Martinez",
            Email = "noah.martinez@businessasusual.demo",
            JobTitle = "Support Engineer",
            EmploymentType = EmploymentType.PartTime,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.UtcNow.AddMonths(-5),
            WorkLocation = "Remote",
            ManagerId = engManagerId,
            SalaryGrade = "L2",
            CreatedAt = DateTime.UtcNow
        };

        context.Employees.AddRange(ceo, engManager, dev1, dev2, salesManager, salesRep, hrManager, financeManager, supportRep);

        // === EMPLOYEE <-> DEPARTMENT ASSIGNMENTS ===
        context.EmployeeDepartments.AddRange(
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = ceoId, DepartmentId = engineeringId, IsPrimary = false, AllocationPercentage = 0, JoinedDate = ceo.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = engManagerId, DepartmentId = engineeringId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = engManager.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = dev1Id, DepartmentId = engineeringId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = dev1.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = dev2Id, DepartmentId = engineeringId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = dev2.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = supportRepId, DepartmentId = supportId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = supportRep.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = salesManagerId, DepartmentId = salesId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = salesManager.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = salesRepId, DepartmentId = salesId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = salesRep.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = hrManagerId, DepartmentId = hrId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = hrManager.HireDate },
            new EmployeeDepartment { CompanyId = demoCompanyId, EmployeeId = financeManagerId, DepartmentId = financeId, IsPrimary = true, AllocationPercentage = 100, JoinedDate = financeManager.HireDate }
        );

        // === DEPARTMENT MANAGERS ===
        context.DepartmentManagers.AddRange(
            new DepartmentManager { CompanyId = demoCompanyId, DepartmentId = engineeringId, ManagerId = engManagerId, ManagerRole = "Department Head", IsPrimary = true, StartDate = engManager.HireDate },
            new DepartmentManager { CompanyId = demoCompanyId, DepartmentId = supportId, ManagerId = engManagerId, ManagerRole = "Department Head", IsPrimary = true, StartDate = engManager.HireDate },
            new DepartmentManager { CompanyId = demoCompanyId, DepartmentId = salesId, ManagerId = salesManagerId, ManagerRole = "Department Head", IsPrimary = true, StartDate = salesManager.HireDate },
            new DepartmentManager { CompanyId = demoCompanyId, DepartmentId = hrId, ManagerId = hrManagerId, ManagerRole = "Department Head", IsPrimary = true, StartDate = hrManager.HireDate },
            new DepartmentManager { CompanyId = demoCompanyId, DepartmentId = financeId, ManagerId = financeManagerId, ManagerRole = "Department Head", IsPrimary = true, StartDate = financeManager.HireDate }
        );

        await context.SaveChangesAsync();

        // === COMPENSATION RECORDS ===
        context.CompensationRecords.AddRange(
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = ceoId, AnnualSalary = 220000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = ceo.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = engManagerId, AnnualSalary = 165000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = engManager.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = dev1Id, AnnualSalary = 135000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = dev1.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = dev2Id, AnnualSalary = 105000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = dev2.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = salesManagerId, AnnualSalary = 145000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = salesManager.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = salesRepId, AnnualSalary = 78000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = salesRep.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = hrManagerId, AnnualSalary = 130000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = hrManager.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = financeManagerId, AnnualSalary = 140000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = financeManager.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow },
            new CompensationRecord { CompanyId = demoCompanyId, EmployeeId = supportRepId, AnnualSalary = 62000m, ChangeType = CompensationChangeType.Hire, EffectiveDate = supportRep.HireDate, IsCurrent = true, CreatedAt = DateTime.UtcNow }
        );

        // === PERFORMANCE REVIEWS ===
        context.PerformanceReviews.AddRange(
            new PerformanceReview { CompanyId = demoCompanyId, EmployeeId = dev1Id, ReviewerName = "Marcus Chen", ReviewCycle = "2025 Annual", DueDate = DateTime.UtcNow.AddMonths(-1), CompletedDate = DateTime.UtcNow.AddMonths(-1), Status = PerformanceReviewStatus.Completed, OverallRating = 4, Notes = "Strong technical contributor, exceeded goals." },
            new PerformanceReview { CompanyId = demoCompanyId, EmployeeId = dev2Id, ReviewerName = "Marcus Chen", ReviewCycle = "2025 Annual", DueDate = DateTime.UtcNow.AddDays(-10), Status = PerformanceReviewStatus.InProgress, Notes = "Review in progress." },
            new PerformanceReview { CompanyId = demoCompanyId, EmployeeId = salesRepId, ReviewerName = "Diana Okafor", ReviewCycle = "2025 Annual", DueDate = DateTime.UtcNow.AddDays(15), Status = PerformanceReviewStatus.NotStarted },
            new PerformanceReview { CompanyId = demoCompanyId, EmployeeId = supportRepId, ReviewerName = "Marcus Chen", ReviewCycle = "2025 Mid-Year", DueDate = DateTime.UtcNow.AddDays(-30), Status = PerformanceReviewStatus.Overdue },
            new PerformanceReview { CompanyId = demoCompanyId, EmployeeId = financeManagerId, ReviewerName = "Alexandra Reyes", ReviewCycle = "2025 Annual", DueDate = DateTime.UtcNow.AddMonths(-2), CompletedDate = DateTime.UtcNow.AddMonths(-2), Status = PerformanceReviewStatus.Completed, OverallRating = 5, Notes = "Outstanding leadership." }
        );

        // === COURSES ===
        var courseLeadership = new Course { CompanyId = demoCompanyId, Title = "Leadership Fundamentals", Category = "Leadership", Instructor = "Alexandra Reyes", Duration = "4 weeks", Format = "Online", EnrolledCount = 12, Capacity = 20, CompletionRate = 75, Status = CourseStatus.Active, Description = "Core leadership skills for new and aspiring managers." };
        var courseSecurity = new Course { CompanyId = demoCompanyId, Title = "Secure Coding Practices", Category = "Engineering", Instructor = "Marcus Chen", Duration = "2 weeks", Format = "Online", EnrolledCount = 8, Capacity = 15, CompletionRate = 90, Status = CourseStatus.Active, Description = "Best practices for writing secure, maintainable code." };
        var courseSales = new Course { CompanyId = demoCompanyId, Title = "Consultative Selling", Category = "Sales", Instructor = "Diana Okafor", Duration = "3 weeks", Format = "In-Person", EnrolledCount = 6, Capacity = 10, CompletionRate = 60, Status = CourseStatus.Upcoming, Description = "Techniques for building long-term customer relationships." };
        var courseCompliance = new Course { CompanyId = demoCompanyId, Title = "Workplace Compliance Training", Category = "Compliance", Instructor = "Samuel Ibrahim", Duration = "1 week", Format = "Online", EnrolledCount = 20, Capacity = 25, CompletionRate = 100, Status = CourseStatus.Completed, Description = "Mandatory annual compliance and ethics training." };
        context.Courses.AddRange(courseLeadership, courseSecurity, courseSales, courseCompliance);
        await context.SaveChangesAsync();

        // SourceEventId is a per-event idempotency key (unique index on
        // TrainingCompletions.SourceEventId), so each seeded row needs its own
        // unique value instead of the default Guid.Empty for all rows, which
        // violated the unique constraint on the 2nd+ insert and aborted seeding.
        context.TrainingCompletions.AddRange(
            new TrainingCompletion { CompanyId = demoCompanyId, EmployeeId = dev1Id, CourseId = courseSecurity.Id, CourseName = courseSecurity.Title, CompletionDate = DateTime.UtcNow.AddMonths(-2), SourceEventId = Guid.NewGuid() },
            new TrainingCompletion { CompanyId = demoCompanyId, EmployeeId = dev2Id, CourseId = courseSecurity.Id, CourseName = courseSecurity.Title, CompletionDate = DateTime.UtcNow.AddMonths(-1), SourceEventId = Guid.NewGuid() },
            new TrainingCompletion { CompanyId = demoCompanyId, EmployeeId = engManagerId, CourseId = courseLeadership.Id, CourseName = courseLeadership.Title, CompletionDate = DateTime.UtcNow.AddMonths(-3), SourceEventId = Guid.NewGuid() },
            new TrainingCompletion { CompanyId = demoCompanyId, EmployeeId = salesManagerId, CourseId = courseCompliance.Id, CourseName = courseCompliance.Title, CompletionDate = DateTime.UtcNow.AddDays(-20), SourceEventId = Guid.NewGuid() },
            new TrainingCompletion { CompanyId = demoCompanyId, EmployeeId = hrManagerId, CourseId = courseCompliance.Id, CourseName = courseCompliance.Title, CompletionDate = DateTime.UtcNow.AddDays(-20), SourceEventId = Guid.NewGuid() }
        );

        // === TIME-OFF REQUESTS ===
        context.TimeOffRequests.AddRange(
            new TimeOffRequest { CompanyId = demoCompanyId, EmployeeId = dev1Id, Type = TimeOffType.Vacation, StartDate = DateTime.UtcNow.AddDays(10), EndDate = DateTime.UtcNow.AddDays(15), Hours = 40, Status = TimeOffStatus.Pending, RequestedDate = DateTime.UtcNow.AddDays(-3), AnnualBalanceHours = 120 },
            new TimeOffRequest { CompanyId = demoCompanyId, EmployeeId = dev2Id, Type = TimeOffType.Sick, StartDate = DateTime.UtcNow.AddDays(-5), EndDate = DateTime.UtcNow.AddDays(-4), Hours = 16, Status = TimeOffStatus.Approved, RequestedDate = DateTime.UtcNow.AddDays(-6), DecisionDate = DateTime.UtcNow.AddDays(-5), AnnualBalanceHours = 80 },
            new TimeOffRequest { CompanyId = demoCompanyId, EmployeeId = salesRepId, Type = TimeOffType.Personal, StartDate = DateTime.UtcNow.AddDays(3), EndDate = DateTime.UtcNow.AddDays(3), Hours = 8, Status = TimeOffStatus.Approved, RequestedDate = DateTime.UtcNow.AddDays(-10), DecisionDate = DateTime.UtcNow.AddDays(-9), AnnualBalanceHours = 96 },
            new TimeOffRequest { CompanyId = demoCompanyId, EmployeeId = supportRepId, Type = TimeOffType.Vacation, StartDate = DateTime.UtcNow.AddDays(20), EndDate = DateTime.UtcNow.AddDays(25), Hours = 40, Status = TimeOffStatus.Pending, RequestedDate = DateTime.UtcNow.AddDays(-1), AnnualBalanceHours = 60 },
            new TimeOffRequest { CompanyId = demoCompanyId, EmployeeId = financeManagerId, Type = TimeOffType.Unpaid, StartDate = DateTime.UtcNow.AddDays(-30), EndDate = DateTime.UtcNow.AddDays(-25), Hours = 40, Status = TimeOffStatus.Denied, RequestedDate = DateTime.UtcNow.AddDays(-35), DecisionDate = DateTime.UtcNow.AddDays(-32), AnnualBalanceHours = 100 }
        );

        // === EMPLOYEE DEMOGRAPHICS ===
        context.EmployeeDemographics.AddRange(
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = ceoId, Gender = "Female", AgeRangeMin = 45, AgeRangeMax = 54, IsVeteran = false, HasDisability = false, CreatedAt = DateTime.UtcNow },
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = engManagerId, Gender = "Male", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false, CreatedAt = DateTime.UtcNow },
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = dev1Id, Gender = "Female", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = false, HasDisability = false, CreatedAt = DateTime.UtcNow },
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = dev2Id, Gender = "Male", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = true, HasDisability = false, CreatedAt = DateTime.UtcNow },
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = salesManagerId, Gender = "Female", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false, CreatedAt = DateTime.UtcNow },
            new EmployeeDemographics { CompanyId = demoCompanyId, EmployeeId = supportRepId, Gender = "Male", AgeRangeMin = 18, AgeRangeMax = 24, IsVeteran = false, HasDisability = true, CreatedAt = DateTime.UtcNow }
        );

        // === APPLICANTS ===
        context.Applicants.AddRange(
            new Applicant { CompanyId = demoCompanyId, Name = "Emma Thompson", Email = "emma.thompson@example.com", Position = "Software Engineer", Status = ApplicantStatus.Interview, AppliedDate = DateTime.UtcNow.AddDays(-14), Experience = "5 years", Phone = "555-0110" },
            new Applicant { CompanyId = demoCompanyId, Name = "Liam Garcia", Email = "liam.garcia@example.com", Position = "Account Executive", Status = ApplicantStatus.Screening, AppliedDate = DateTime.UtcNow.AddDays(-7), Experience = "3 years", Phone = "555-0111" },
            new Applicant { CompanyId = demoCompanyId, Name = "Olivia Nguyen", Email = "olivia.nguyen@example.com", Position = "HR Coordinator", Status = ApplicantStatus.Applied, AppliedDate = DateTime.UtcNow.AddDays(-2), Experience = "2 years", Phone = "555-0112" },
            new Applicant { CompanyId = demoCompanyId, Name = "Ethan Brown", Email = "ethan.brown@example.com", Position = "Support Engineer", Status = ApplicantStatus.Offer, AppliedDate = DateTime.UtcNow.AddDays(-21), Experience = "4 years", Phone = "555-0113" }
        );

        await context.SaveChangesAsync();
        Console.WriteLine("✅ HR demo data seeded: 5 departments, 9 employees, compensation, reviews, courses, time-off, demographics, applicants.");
    }
}
