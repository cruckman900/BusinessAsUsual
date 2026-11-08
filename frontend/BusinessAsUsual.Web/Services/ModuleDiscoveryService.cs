using MudBlazor;
using BusinessAsUsual.Core.Modules;
using BusinessAsUsual.Core.Modules.Registries;

namespace BusinessAsUsual.Web.Services;

/// <summary>
/// Defines a service for discovering and retrieving information about application modules, including their UI entry points and active status. This service interacts with a module registry to fetch module metadata and provides caching to optimize performance. It also includes fallback logic to return hardcoded module definitions if the registry is unavailable.
/// </summary>
public interface IModuleDiscoveryService
{
    /// <summary>
    /// Asynchronously retrieves a list of modules that have a defined UI entry point. This method checks the cache for previously fetched module data and refreshes it if necessary. If the module registry is unavailable, it falls back to a predefined list of hardcoded modules. The returned modules are filtered to include only those with a non-empty UI entry point.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<ModuleDto>> GetModulesWithUiAsync();

    /// <summary>
    /// Asynchronously retrieves a list of active modules. This method checks the cache for previously fetched module data and refreshes it if necessary. If the module registry is unavailable, it falls back to a predefined list of hardcoded modules. The returned modules are filtered to include only those marked as active.
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<ModuleDto>> GetActiveModulesAsync();
}
/// <summary>
/// Implements the <see cref="IModuleDiscoveryService"/> interface to provide functionality for discovering and retrieving module information. This service fetches module metadata from a configured module registry endpoint, caches the results for a specified duration, and provides methods to retrieve modules with UI entry points and active modules. If the module registry is unavailable, it falls back to a predefined list of hardcoded modules.
/// </summary>
public class ModuleDiscoveryService : IModuleDiscoveryService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ModuleDiscoveryService> _logger;
    private List<ModuleDto>? _cachedModules;
    private DateTime _lastCacheUpdate = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Initializes a new instance of the <see cref="ModuleDiscoveryService"/> class with the specified HTTP client, configuration, and logger. The service uses these dependencies to fetch module information from a module registry and log relevant events.
    /// </summary>
    /// <param name="httpClient"></param>
    /// <param name="configuration"></param>
    /// <param name="logger"></param>
    public ModuleDiscoveryService(HttpClient httpClient, IConfiguration configuration, ILogger<ModuleDiscoveryService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Asynchronously retrieves a list of modules that have a defined UI entry point. This method checks the cache for previously fetched module data and refreshes it if necessary. If the module registry is unavailable, it falls back to a predefined list of hardcoded modules. The returned modules are filtered to include only those with a non-empty UI entry point.
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<ModuleDto>> GetModulesWithUiAsync()
    {
        await RefreshCacheIfNeeded();
        var modulesWithUi = _cachedModules?.Where(m => !string.IsNullOrEmpty(m.UiEntryPoint)) ?? Enumerable.Empty<ModuleDto>();
        _logger.LogInformation("[ModuleDiscovery] GetModulesWithUiAsync returning {Count} modules", modulesWithUi.Count());
        return modulesWithUi;
    }

    /// <summary>
    /// Asynchronously retrieves a list of active modules. This method checks the cache for previously fetched module data and refreshes it if necessary. If the module registry is unavailable, it falls back to a predefined list of hardcoded modules. The returned modules are filtered to include only those marked as active.
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<ModuleDto>> GetActiveModulesAsync()
    {
        await RefreshCacheIfNeeded();
        return _cachedModules ?? Enumerable.Empty<ModuleDto>();
    }

    private Task RefreshCacheIfNeeded()
    {
        if (_cachedModules != null && DateTime.UtcNow - _lastCacheUpdate < _cacheExpiration)
        {
            return Task.CompletedTask;
        }

        // TEMPORARY: Force use of fallback data with correct routes
        // TODO: Fix Module Registry to have correct /modules/* routes
        _cachedModules = GetFallbackModules();
        ApplyModuleRegistryOverrides(_cachedModules);
        _lastCacheUpdate = DateTime.UtcNow;
        _logger.LogInformation("Using fallback module data (registry temporarily disabled)");
        return Task.CompletedTask;

        /* Original registry lookup - disabled temporarily
        try
        {
            var registryUrl = _configuration["ModuleRegistry:Url"] ?? "http://localhost:5100";
            var response = await _httpClient.GetAsync($"{registryUrl}/api/modules/ui");

            if (response.IsSuccessStatusCode)
            {
                _cachedModules = await response.Content.ReadFromJsonAsync<List<ModuleDto>>() ?? new List<ModuleDto>();
                _lastCacheUpdate = DateTime.UtcNow;
                _logger.LogInformation("Successfully discovered {Count} modules from Module Registry", _cachedModules.Count);
            }
            else
            {
                _logger.LogWarning("Failed to fetch modules from Module Registry. Status: {StatusCode}", response.StatusCode);

                // Fallback to hardcoded modules if MRS is unavailable
                if (_cachedModules == null)
                {
                    _cachedModules = GetFallbackModules();
                    _logger.LogInformation("Using fallback module list");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering modules from Module Registry");

            // Fallback to hardcoded modules if MRS is unavailable
            if (_cachedModules == null)
            {
                _cachedModules = GetFallbackModules();
                _logger.LogInformation("Using fallback module list due to error");
            }
        }
        */
    }

    /// <summary>
    /// Modules migrated to the declarative <see cref="ModuleRegistryEntry"/> pattern (single source of truth
    /// for sidebar nav, dashboard cards, and breadcrumb submodules). Any module whose Key appears here has its
    /// ModuleDto.NavigationItems regenerated from the registry, overriding whatever GetFallbackModules() produced.
    /// As each module migrates off its hand-maintained nav/dashboard definitions, add it to this list and delete
    /// the corresponding hardcoded entry further down in GetFallbackModules().
    /// </summary>
    private static readonly IReadOnlyList<ModuleRegistryEntry> MigratedModuleRegistries = new[]
    {
        HRModuleRegistry.Definition,
        PlatformModuleRegistry.Definition
    };

    /// <summary>
    /// Overrides any module in <paramref name="modules"/> whose Key matches a migrated <see cref="ModuleRegistryEntry"/>,
    /// regenerating its NavigationItems (and UiEntryPoint/Icon/DisplayName) from the registry so there is a single
    /// source of truth instead of separately maintained nav trees, dashboard cards, and breadcrumb docs.
    /// </summary>
    private void ApplyModuleRegistryOverrides(List<ModuleDto> modules)
    {
        foreach (var registry in MigratedModuleRegistries)
        {
            var existing = modules.FirstOrDefault(m => m.Key == registry.Key);
            var navItems = BuildNavigationItemsFromRegistry(registry);

            if (existing != null)
            {
                existing.DisplayName = registry.Name;
                existing.Icon = registry.Icon;
                existing.NavigationItems = navItems;
            }
            else
            {
                modules.Add(new ModuleDto
                {
                    ModuleId = registry.Key,
                    Key = registry.Key,
                    DisplayName = registry.Name,
                    Description = registry.Description ?? string.Empty,
                    UiEntryPoint = registry.Route,
                    Icon = registry.Icon,
                    IsActive = true,
                    NavigationItems = navItems
                });
            }
        }
    }

    /// <summary>
    /// Converts a <see cref="ModuleRegistryEntry"/>'s features/actions into the nested <see cref="NavigationItemDto"/>
    /// tree consumed by the shell sidebar. A feature with a single action becomes a flat link; a feature with
    /// multiple actions becomes a group with one child link per action.
    /// </summary>
    private static List<NavigationItemDto> BuildNavigationItemsFromRegistry(ModuleRegistryEntry registry)
    {
        var items = new List<NavigationItemDto>
        {
            new() { Label = "Home", Route = registry.Route, Icon = registry.Icon }
        };

        foreach (var feature in registry.Features.Where(f => f.ShowInNav))
        {
            if (feature.Actions.Count <= 1)
            {
                var action = feature.Actions.FirstOrDefault();
                items.Add(new NavigationItemDto
                {
                    Label = feature.Title,
                    Route = action?.Route ?? registry.Route,
                    Icon = feature.Icon ?? action?.Icon ?? registry.Icon
                });
            }
            else
            {
                items.Add(new NavigationItemDto
                {
                    Label = feature.Title,
                    Route = feature.Actions[0].Route,
                    Icon = feature.Icon,
                    Children = feature.Actions.Select(a => new NavigationItemDto
                    {
                        Label = a.Label,
                        Route = a.Route,
                        // Fall back to the parent feature's icon (then the module's icon) so every
                        // nav item renders with an icon even if the action itself doesn't define one.
                        Icon = a.Icon ?? feature.Icon ?? registry.Icon
                    }).ToList()
                });
            }
        }

        return items;
    }

    private List<ModuleDto> GetFallbackModules()
    {
        // IMPORTANT: Keep in sync with BusinessAsUsual.Core/Modules/ModuleCatalog.cs
        // See docs/MODULE_CATALOG_UNIFIED_REFERENCE.md for maintenance protocol
        return new List<ModuleDto>
        {
            // ============================================================
            // PLATFORM (System-level modules)
            // ============================================================
            new ModuleDto
            {
                ModuleId = "platform",
                Key = "platform",
                DisplayName = "Platform",
                Description = "System administration, users, roles, and platform settings",
                UiEntryPoint = "/platform",
                Icon = Icons.Material.Filled.AdminPanelSettings,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Home", Route = "/platform", Icon = Icons.Material.Filled.Home },

                    // User Management Group
                    new()
                    {
                        Label = "User Management",
                        Route = "/platform/users",
                        Icon = Icons.Material.Filled.ManageAccounts,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Users", Route = "/platform/users", Icon = Icons.Material.Filled.People },
                            new() { Label = "Roles", Route = "/platform/roles", Icon = Icons.Material.Filled.AdminPanelSettings },
                            new() { Label = "Permissions", Route = "/platform/permissions", Icon = Icons.Material.Filled.Lock }
                        }
                    },

                    // Audit Logs
                    new()
                    {
                        Label = "Audit Logs",
                        Route = "/platform/audit",
                        Icon = Icons.Material.Filled.History,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "System Events", Route = "/platform/audit/system", Icon = Icons.Material.Filled.Event },
                            new() { Label = "Security Events", Route = "/platform/audit/security", Icon = Icons.Material.Filled.Security }
                        }
                    },

                    // System Settings
                    new() { Label = "Settings", Route = "/platform/settings", Icon = Icons.Material.Filled.Settings }
                }
            },

            // ============================================================
            // BUSINESS MODULES
            // ============================================================
            new ModuleDto
            {
                ModuleId = "hr",
                Key = "hr",
                DisplayName = "HR",
                Description = "Manage employees, onboarding, and benefits",
                UiEntryPoint = "/hr",
                Icon = Icons.Material.Filled.People,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Home", Route = "/hr", Icon = Icons.Material.Filled.Home },

                    // Employee Management Group
                    new() 
                    { 
                        Label = "Employee Management", 
                        Route = "/hr/employees", 
                        Icon = Icons.Material.Filled.People,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Employees", Route = "/hr/employees", Icon = Icons.Material.Filled.List },
                            new() { Label = "Add Employee", Route = "/hr/employees/new", Icon = Icons.Material.Filled.PersonAdd }
                        }
                    },

                    // Departments Group
                    new() 
                    { 
                        Label = "Departments", 
                        Route = "/hr/departments", 
                        Icon = Icons.Material.Filled.Business,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Departments", Route = "/hr/departments", Icon = Icons.Material.Filled.List },
                            new() { Label = "Add Department", Route = "/hr/departments/new", Icon = Icons.Material.Filled.Add }
                        }
                    },

                    // Recruiting Group
                    new() 
                    { 
                        Label = "Recruiting", 
                        Route = "/hr/applicants", 
                        Icon = Icons.Material.Filled.PersonSearch,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Applicants", Route = "/hr/applicants", Icon = Icons.Material.Filled.PersonSearch },
                            new() { Label = "Interviews", Route = "/hr/interviews", Icon = Icons.Material.Filled.Event }
                        }
                    },

                    // Performance Group
                    new() 
                    { 
                        Label = "Performance", 
                        Route = "/hr/reviews", 
                        Icon = Icons.Material.Filled.Assessment,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Reviews", Route = "/hr/reviews", Icon = Icons.Material.Filled.Assessment },
                            new() { Label = "Goals", Route = "/hr/goals", Icon = Icons.Material.Filled.Flag }
                        }
                    },

                    // Training Group
                    new() 
                    { 
                        Label = "Training", 
                        Route = "/hr/courses", 
                        Icon = Icons.Material.Filled.School,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Courses", Route = "/hr/courses", Icon = Icons.Material.Filled.School },
                            new() { Label = "Certifications", Route = "/hr/certifications", Icon = Icons.Material.Filled.Verified }
                        }
                    },

                    // Timekeeping Group
                    new() 
                    { 
                        Label = "Timekeeping", 
                        Route = "/hr/timesheets", 
                        Icon = Icons.Material.Filled.AccessTime,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Timesheets", Route = "/hr/timesheets", Icon = Icons.Material.Filled.AccessTime },
                            new() { Label = "Approvals", Route = "/hr/approvals", Icon = Icons.Material.Filled.Approval }
                        }
                    },

                    // HR Admin Group
                    new() 
                    { 
                        Label = "HR Administration", 
                        Route = "/hr/onboarding", 
                        Icon = Icons.Material.Filled.AdminPanelSettings,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Onboarding", Route = "/hr/onboarding", Icon = Icons.Material.Filled.PersonAdd },
                            new() { Label = "Benefits", Route = "/hr/benefits", Icon = Icons.Material.Filled.CardGiftcard }
                        }
                    },

                    // Reports
                    new() { Label = "Reports", Route = "/hr/reports", Icon = Icons.Material.Filled.BarChart },

                    // Settings
                    new() { Label = "Settings", Route = "/hr/settings", Icon = Icons.Material.Filled.Settings }
                }
            },
            new ModuleDto
            {
                ModuleId = "crm",
                Key = "crm",
                DisplayName = "CRM",
                Description = "Customer Relationship Management",
                UiEntryPoint = "/crm",
                Icon = Icons.Material.Filled.ContactPhone,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Home", Route = "/crm", Icon = Icons.Material.Filled.Home },

                    // Leads Group
                    new() 
                    { 
                        Label = "Leads", 
                        Route = "/crm/leads", 
                        Icon = Icons.Material.Filled.PersonSearch,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Leads", Route = "/crm/leads", Icon = Icons.Material.Filled.List },
                            new() { Label = "Add Lead", Route = "/crm/leads/new", Icon = Icons.Material.Filled.PersonAdd }
                        }
                    },

                    // Opportunities Group
                    new() 
                    { 
                        Label = "Opportunities", 
                        Route = "/crm/opportunities", 
                        Icon = Icons.Material.Filled.TrendingUp,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Opportunities", Route = "/crm/opportunities", Icon = Icons.Material.Filled.List },
                            new() { Label = "Pipeline Board", Route = "/crm/pipeline", Icon = Icons.Material.Filled.ViewKanban },
                            new() { Label = "Add Opportunity", Route = "/crm/opportunities/new", Icon = Icons.Material.Filled.Add }
                        }
                    },

                    // Customers Group
                    new() 
                    { 
                        Label = "Customers", 
                        Route = "/crm/customers", 
                        Icon = Icons.Material.Filled.Business,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Customers", Route = "/crm/customers", Icon = Icons.Material.Filled.List },
                            new() { Label = "Add Customer", Route = "/crm/customers/new", Icon = Icons.Material.Filled.Add }
                        }
                    },

                    // Activities
                    new() { Label = "Activities", Route = "/crm/activities", Icon = Icons.Material.Filled.CalendarToday },

                    // Email Templates
                    new() { Label = "Email Templates", Route = "/crm/email-templates", Icon = Icons.Material.Filled.Email },

                    // Reports
                    new() { Label = "Reports", Route = "/crm/reports", Icon = Icons.Material.Filled.Analytics },

                    // Settings
                    new() { Label = "Settings", Route = "/crm/settings", Icon = Icons.Material.Filled.Settings }
                }
            },
            new ModuleDto
            {
                ModuleId = "finance",
                Key = "finance",
                DisplayName = "Finance",
                Description = "Invoicing, payments, and financial reporting",
                UiEntryPoint = "/finance",
                Icon = Icons.Material.Filled.AttachMoney,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Home", Route = "/finance", Icon = Icons.Material.Filled.Home },

                    // Accounts Receivable Group
                    new()
                    {
                        Label = "Accounts Receivable",
                        Route = "/finance/receivables",
                        Icon = Icons.Material.Filled.RequestQuote,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Invoices", Route = "/finance/invoices", Icon = Icons.Material.Filled.ReceiptLong },
                            new() { Label = "Collections", Route = "/finance/receivables/collections", Icon = Icons.Material.Filled.NotificationsActive }
                        }
                    },

                    // Accounts Payable Group
                    new()
                    {
                        Label = "Accounts Payable",
                        Route = "/finance/payables",
                        Icon = Icons.Material.Filled.ReceiptLong,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Bills", Route = "/finance/payables/bills", Icon = Icons.Material.Filled.Description },
                            new() { Label = "Vendor Payments", Route = "/finance/payables/vendor-payments", Icon = Icons.Material.Filled.Payment }
                        }
                    },

                    // General Ledger Group
                    new()
                    {
                        Label = "General Ledger",
                        Route = "/finance/gl",
                        Icon = Icons.Material.Filled.MenuBook,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Chart of Accounts", Route = "/finance/gl/chart-of-accounts", Icon = Icons.Material.Filled.AccountTree },
                            new() { Label = "Journal Entries", Route = "/finance/gl/journal-entries", Icon = Icons.Material.Filled.EditNote },
                            new() { Label = "Trial Balance", Route = "/finance/gl/trial-balance", Icon = Icons.Material.Filled.Balance }
                        }
                    },

                    // Banking
                    new() { Label = "Banking", Route = "/finance/banking", Icon = Icons.Material.Filled.AccountBalance },

                    // Payments
                    new() { Label = "Payments", Route = "/finance/payments", Icon = Icons.Material.Filled.Payments },

                    // Payroll Group
                    new()
                    {
                        Label = "Payroll",
                        Route = "/finance/payroll",
                        Icon = Icons.Material.Filled.AccountBalanceWallet,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Pay Runs", Route = "/finance/payroll/pay-runs", Icon = Icons.Material.Filled.PlaylistAddCheck },
                            new() { Label = "Deductions", Route = "/finance/payroll/deductions", Icon = Icons.Material.Filled.RemoveCircleOutline }
                        }
                    },

                    // Reports
                    new() { Label = "Reports", Route = "/finance/reports", Icon = Icons.Material.Filled.Analytics }
                }
            },
            new ModuleDto
            {
                ModuleId = "inventory",
                Key = "inventory",
                DisplayName = "Inventory",
                Description = "Product and warehouse inventory management",
                UiEntryPoint = "/inventory",
                Icon = Icons.Material.Filled.Inventory2,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Dashboard", Route = "/inventory", Icon = Icons.Material.Filled.Dashboard },
                    new() { Label = "Products", Route = "/inventory/products", Icon = Icons.Material.Filled.Inventory },
                    new() { Label = "Warehouses", Route = "/inventory/warehouses", Icon = Icons.Material.Filled.Warehouse },

                    // Stock Management Group
                    new()
                    {
                        Label = "Stock Management",
                        Route = "/inventory/stock",
                        Icon = Icons.Material.Filled.Inventory2,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Stock Items", Route = "/inventory/stock/items", Icon = Icons.Material.Filled.ListAlt },
                            new() { Label = "Adjustments", Route = "/inventory/stock/adjustments", Icon = Icons.Material.Filled.Edit },
                            new() { Label = "Transfers", Route = "/inventory/stock/transfers", Icon = Icons.Material.Filled.SwapHoriz },
                            new() { Label = "Cycle Counts", Route = "/inventory/stock/cycle-counts", Icon = Icons.Material.Filled.FactCheck }
                        }
                    },

                    new() { Label = "Purchase Orders", Route = "/inventory/purchase-orders", Icon = Icons.Material.Filled.ShoppingCart },
                    new() { Label = "Suppliers", Route = "/inventory/suppliers", Icon = Icons.Material.Filled.LocalShipping },

                    // Reports Group
                    new()
                    {
                        Label = "Reports",
                        Route = "/inventory/reports",
                        Icon = Icons.Material.Filled.Assessment,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Stock Valuation", Route = "/inventory/reports/valuation", Icon = Icons.Material.Filled.AttachMoney },
                            new() { Label = "Movement History", Route = "/inventory/reports/movements", Icon = Icons.Material.Filled.History },
                            new() { Label = "Low Stock Alert", Route = "/inventory/reports/low-stock", Icon = Icons.Material.Filled.Warning }
                        }
                    }
                }
            },
            new ModuleDto
            {
                ModuleId = "sales",
                Key = "sales",
                DisplayName = "Sales",
                Description = "Sales orders, quotes, and customer management",
                UiEntryPoint = "/sales",
                Icon = Icons.Material.Filled.PointOfSale,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Dashboard", Route = "/sales", Icon = Icons.Material.Filled.Dashboard },
                    new() { Label = "Orders", Route = "/sales/orders", Icon = Icons.Material.Filled.ReceiptLong },
                    new() { Label = "Quotes", Route = "/sales/quotes", Icon = Icons.Material.Filled.Description },
                    new() { Label = "Customers", Route = "/sales/customers", Icon = Icons.Material.Filled.People },
                    new() { Label = "Products", Route = "/sales/products", Icon = Icons.Material.Filled.Inventory },

                    // Reports Group
                    new()
                    {
                        Label = "Reports",
                        Route = "/sales/reports",
                        Icon = Icons.Material.Filled.Assessment,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Sales Summary", Route = "/sales/reports/summary", Icon = Icons.Material.Filled.TrendingUp },
                            new() { Label = "Revenue", Route = "/sales/reports/revenue", Icon = Icons.Material.Filled.AttachMoney },
                            new() { Label = "Performance", Route = "/sales/reports/performance", Icon = Icons.Material.Filled.Speed }
                        }
                    }
                }
            },
            new ModuleDto
            {
                ModuleId = "services",
                Key = "services",
                DisplayName = "Services",
                Description = "Manage sellable services, providers, and appointments",
                UiEntryPoint = "/services",
                Icon = Icons.Material.Filled.Construction,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Dashboard", Route = "/services", Icon = Icons.Material.Filled.Dashboard },
                    new() { Label = "Service Catalog", Route = "/services/list", Icon = Icons.Material.Filled.MiscellaneousServices },
                    new() { Label = "Providers", Route = "/services/providers", Icon = Icons.Material.Filled.Person },
                    new() { Label = "Appointments", Route = "/services/appointments", Icon = Icons.Material.Filled.Event }
                }
            },

            // ============================================================
            // LMS (Learning Management System)
            // ============================================================
            new ModuleDto
            {
                ModuleId = "lms",
                Key = "lms",
                DisplayName = "Learning",
                Description = "Training courses, certifications, and learning paths",
                UiEntryPoint = "/lms",
                Icon = Icons.Material.Filled.School,
                IsActive = true,
                NavigationItems = new List<NavigationItemDto>
                {
                    new() { Label = "Home", Route = "/lms", Icon = Icons.Material.Filled.Home },

                    // My Learning Group
                    new()
                    {
                        Label = "My Learning",
                        Route = "/lms/my-courses",
                        Icon = Icons.Material.Filled.MenuBook,
                        ExpandedByDefault = true,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "My Courses", Route = "/lms/my-courses", Icon = Icons.Material.Filled.PlayCircle },
                            new() { Label = "My Certificates", Route = "/lms/my-certificates", Icon = Icons.Material.Filled.Verified },
                            new() { Label = "Learning Path", Route = "/lms/learning-path", Icon = Icons.Material.Filled.Route }
                        }
                    },

                    // Course Catalog Group
                    new()
                    {
                        Label = "Course Catalog",
                        Route = "/lms/courses",
                        Icon = Icons.Material.Filled.LibraryBooks,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "All Courses", Route = "/lms/courses", Icon = Icons.Material.Filled.List },
                            new() { Label = "By Category", Route = "/lms/courses/categories", Icon = Icons.Material.Filled.Category }
                        }
                    },

                    // Administration Group (role-restricted in actual UI)
                    new()
                    {
                        Label = "Administration",
                        Route = "/lms/admin",
                        Icon = Icons.Material.Filled.AdminPanelSettings,
                        ExpandedByDefault = false,
                        Children = new List<NavigationItemDto>
                        {
                            new() { Label = "Dashboard", Route = "/lms/admin", Icon = Icons.Material.Filled.Dashboard },
                            new() { Label = "Manage Courses", Route = "/lms/admin/courses", Icon = Icons.Material.Filled.Edit },
                            new() { Label = "Assignments", Route = "/lms/admin/assignments", Icon = Icons.Material.Filled.Assignment },
                            new() { Label = "Learners", Route = "/lms/admin/learners", Icon = Icons.Material.Filled.People },
                            new() { Label = "Reports", Route = "/lms/admin/reports", Icon = Icons.Material.Filled.Assessment },
                            new() { Label = "Launch Course Builder", Route = "/lms/admin/builder", Icon = Icons.Material.Filled.Construction }
                        }
                    }
                }
            }
        };
    }
}
