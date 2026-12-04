using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for LMS (Learning Management System) module navigation, dashboard
    /// cards, and breadcrumb submodules. Mirrors the pattern established by
    /// <see cref="HRModuleRegistry"/>/<see cref="CrmModuleRegistry"/>: routes point at
    /// services/LearningManagement/LMS.Web, which runs embedded inside the BusinessAsUsual.Web
    /// shell (iframe) once wired in, same as HR.Web/CRM.Web.
    /// </summary>
    public static class LMSModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "lms",
            Name = "Learning Management",
            Icon = Icons.Material.Filled.School,
            Route = "/lms",
            Description = "Access training, track progress, and manage learning initiatives.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "my-courses",
                    Title = "My Courses",
                    DashboardGroup = "My Learning",
                    Description = "Continue your assigned training courses and track your progress.",
                    Icon = Icons.Material.Filled.PlayCircle,
                    StatKey = "ActiveAssignments",
                    StatSuffix = "Active",
                    CardColor = Color.Primary,
                    CardButtonLabel = "Open My Courses",
                    Actions = new()
                    {
                        new() { Label = "My Courses", Route = "/lms/my-courses", Icon = Icons.Material.Filled.PlayCircle, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "catalog",
                    Title = "Course Catalog",
                    DashboardGroup = "My Learning",
                    Description = "Browse all available training courses.",
                    Icon = Icons.Material.Filled.LibraryBooks,
                    StatKey = "TotalCourses",
                    StatSuffix = "Available",
                    CardColor = Color.Info,
                    CardButtonLabel = "Browse Catalog",
                    Actions = new()
                    {
                        new() { Label = "Course Catalog", Route = "/lms/courses", Icon = Icons.Material.Filled.LibraryBooks, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "certificates",
                    Title = "My Certificates",
                    DashboardGroup = "My Learning",
                    Description = "View earned certificates and achievements.",
                    Icon = Icons.Material.Filled.Verified,
                    StatKey = "MyCertificates",
                    StatSuffix = "Earned",
                    CardColor = Color.Success,
                    CardButtonLabel = "View Certificates",
                    Actions = new()
                    {
                        new() { Label = "My Certificates", Route = "/lms/my-certificates", Icon = Icons.Material.Filled.Verified, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "course-management",
                    Title = "Course Management",
                    DashboardGroup = "Administration",
                    Description = "Create, edit, and publish courses in the course builder.",
                    Icon = Icons.Material.Filled.School,
                    StatKey = "ManagedCourses",
                    StatSuffix = "Courses",
                    CardColor = Color.Secondary,
                    CardButtonLabel = "Manage Courses",
                    Actions = new()
                    {
                        new() { Label = "Course Management", Route = "/lms/admin/courses", Icon = Icons.Material.Filled.School, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Create Course", Route = "/lms/admin/courses/create", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create }
                    }
                },
                new()
                {
                    Key = "learning-paths",
                    Title = "Learning Paths",
                    DashboardGroup = "Administration",
                    Description = "Build guided, multi-course learning journeys.",
                    Icon = Icons.Material.Filled.AltRoute,
                    StatKey = "TotalLearningPaths",
                    StatSuffix = "Paths",
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Learning Paths",
                    Actions = new()
                    {
                        new() { Label = "Learning Paths", Route = "/lms/admin/learning-paths", Icon = Icons.Material.Filled.AltRoute, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "assignments",
                    Title = "Assignments",
                    DashboardGroup = "Administration",
                    Description = "Assign courses to employees and track assignment status.",
                    Icon = Icons.Material.Filled.AssignmentInd,
                    StatKey = "TotalAssignments",
                    StatSuffix = "Total",
                    CardColor = Color.Warning,
                    CardButtonLabel = "Manage Assignments",
                    Actions = new()
                    {
                        new() { Label = "Assignments", Route = "/lms/admin/assignments", Icon = Icons.Material.Filled.AssignmentInd, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "learners",
                    Title = "Learner Progress",
                    DashboardGroup = "Administration",
                    Description = "View learner progress, completions, and engagement.",
                    Icon = Icons.Material.Filled.People,
                    StatKey = "ActiveLearners",
                    StatSuffix = "Active",
                    CardColor = Color.Primary,
                    CardButtonLabel = "View Learners",
                    Actions = new()
                    {
                        new() { Label = "Learner Progress", Route = "/lms/admin/learners", Icon = Icons.Material.Filled.People, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "grade-quizzes",
                    Title = "Grade Quizzes",
                    DashboardGroup = "Administration",
                    Description = "Manually review short-answer quiz responses pending grading.",
                    Icon = Icons.Material.Filled.FactCheck,
                    StatKey = "PendingGrading",
                    StatSuffix = "Pending",
                    CardColor = Color.Error,
                    CardButtonLabel = "Grade Quizzes",
                    Actions = new()
                    {
                        new() { Label = "Grade Quizzes", Route = "/lms/admin/grade-quizzes", Icon = Icons.Material.Filled.FactCheck, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "analytics",
                    DashboardGroup = "Administration",
                    Title = "Analytics",
                    Description = "Quiz performance metrics and learning analytics across all courses.",
                    Icon = Icons.Material.Filled.Analytics,
                    CardColor = Color.Info,
                    CardButtonLabel = "View Analytics",
                    Actions = new()
                    {
                        new() { Label = "Quiz Analytics", Route = "/lms/admin/analytics", Icon = Icons.Material.Filled.Analytics, Kind = ModuleActionKind.Report, PrimaryCardAction = true },
                        new() { Label = "Learning Analytics", Route = "/lms/admin/learning-analytics", Icon = Icons.Material.Filled.QueryStats, Kind = ModuleActionKind.Report }
                    }
                },
                new()
                {
                    Key = "reports",
                    DashboardGroup = "Administration",
                    Title = "Reports",
                    Description = "Course, assignment, and completion reports.",
                    Icon = Icons.Material.Filled.Assessment,
                    CardColor = Color.Dark,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reports", Route = "/lms/admin/reports", Icon = Icons.Material.Filled.Assessment, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
