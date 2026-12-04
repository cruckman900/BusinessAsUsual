using MudBlazor;

namespace BusinessAsUsual.Core.Modules.Registries
{
    /// <summary>
    /// Single source of truth for Finance module navigation, dashboard cards, and breadcrumb submodules.
    /// Replaces the hand-written Finance dashboard card grid and any hand-maintained Finance breadcrumb lists.
    /// </summary>
    public static class FinanceModuleRegistry
    {
        public static ModuleRegistryEntry Definition => new()
        {
            Key = "finance",
            Name = "Finance",
            Icon = Icons.Material.Filled.AccountBalance,
            Route = "/finance",
            Description = "Manage receivables, payables, payroll, and track revenue.",
            Features = new List<ModuleFeature>
            {
                new()
                {
                    Key = "receivables",
                    Title = "Accounts Receivable",
                    Description = "Manage customer invoices and collections.",
                    Icon = Icons.Material.Filled.RequestQuote,
                    StatKey = "TotalOutstanding",
                    StatSuffix = "Outstanding",
                    CardColor = Color.Primary,
                    CardButtonLabel = "Manage Receivables",
                    Actions = new()
                    {
                        new() { Label = "Accounts Receivable", Route = "/finance/receivables", Icon = Icons.Material.Filled.RequestQuote, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Invoices", Route = "/finance/invoices", Icon = Icons.Material.Filled.Receipt, Kind = ModuleActionKind.View },
                        new() { Label = "Create Invoice", Route = "/finance/invoices/create", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create },
                        new() { Label = "Collections", Route = "/finance/receivables/collections", Icon = Icons.Material.Filled.NotificationsActive, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "payables",
                    Title = "Accounts Payable",
                    Description = "Track vendor bills and outgoing payments.",
                    Icon = Icons.Material.Filled.ReceiptLong,
                    StatKey = "OverdueCount",
                    StatSuffix = "Overdue",
                    CardColor = Color.Warning,
                    CardButtonLabel = "Manage Payables",
                    Actions = new()
                    {
                        new() { Label = "Accounts Payable", Route = "/finance/payables", Icon = Icons.Material.Filled.ReceiptLong, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Bills", Route = "/finance/payables/bills", Icon = Icons.Material.Filled.Description, Kind = ModuleActionKind.View },
                        new() { Label = "Create Bill", Route = "/finance/payables/bills/create", Icon = Icons.Material.Filled.Add, Kind = ModuleActionKind.Create },
                        new() { Label = "Vendor Payments", Route = "/finance/payables/vendor-payments", Icon = Icons.Material.Filled.Payment, Kind = ModuleActionKind.View }
                    }
                },
                new()
                {
                    Key = "payments",
                    Title = "Payments",
                    Description = "Record and reconcile incoming payments.",
                    Icon = Icons.Material.Filled.Payments,
                    StatKey = "TotalPaidThisMonth",
                    StatSuffix = "This Month",
                    CardColor = Color.Success,
                    CardButtonLabel = "View Payments",
                    Actions = new()
                    {
                        new() { Label = "Payments", Route = "/finance/payments", Icon = Icons.Material.Filled.Payments, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "payroll",
                    Title = "Payroll",
                    Description = "Run pay cycles and manage deductions.",
                    Icon = Icons.Material.Filled.AccountBalanceWallet,
                    CardColor = Color.Tertiary,
                    CardButtonLabel = "Manage Payroll",
                    Actions = new()
                    {
                        new() { Label = "Payroll", Route = "/finance/payroll", Icon = Icons.Material.Filled.AccountBalanceWallet, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Pay Runs", Route = "/finance/payroll/pay-runs", Icon = Icons.Material.Filled.PlaylistAddCheck, Kind = ModuleActionKind.View },
                        new() { Label = "Deductions", Route = "/finance/payroll/deductions", Icon = Icons.Material.Filled.RemoveCircleOutline, Kind = ModuleActionKind.View },
                        new() { Label = "Configuration", Route = "/finance/payroll/config", Icon = Icons.Material.Filled.Settings, Kind = ModuleActionKind.Settings }
                    }
                },
                new()
                {
                    Key = "banking",
                    Title = "Banking",
                    Description = "Bank accounts, transactions, reconciliation.",
                    Icon = Icons.Material.Filled.AccountBalance,
                    CardColor = Color.Default,
                    CardButtonLabel = "Manage Banking",
                    Actions = new()
                    {
                        new() { Label = "Banking", Route = "/finance/banking", Icon = Icons.Material.Filled.AccountBalance, Kind = ModuleActionKind.View, PrimaryCardAction = true }
                    }
                },
                new()
                {
                    Key = "general-ledger",
                    Title = "General Ledger",
                    Description = "Chart of accounts, journal entries, trial balance.",
                    Icon = Icons.Material.Filled.AccountTree,
                    CardColor = Color.Info,
                    CardButtonLabel = "Manage GL",
                    Actions = new()
                    {
                        new() { Label = "General Ledger", Route = "/finance/gl", Icon = Icons.Material.Filled.AccountTree, Kind = ModuleActionKind.View, PrimaryCardAction = true },
                        new() { Label = "Chart of Accounts", Route = "/finance/gl/chart-of-accounts", Icon = Icons.Material.Filled.AccountTree, Kind = ModuleActionKind.View },
                        new() { Label = "Journal Entries", Route = "/finance/gl/journal-entries", Icon = Icons.Material.Filled.Receipt, Kind = ModuleActionKind.View },
                        new() { Label = "Trial Balance", Route = "/finance/gl/trial-balance", Icon = Icons.Material.Filled.BarChart, Kind = ModuleActionKind.Report }
                    }
                },
                new()
                {
                    Key = "reports",
                    Title = "Reports & Analytics",
                    Description = "Revenue trends and financial reporting.",
                    Icon = Icons.Material.Filled.Assessment,
                    CardColor = Color.Dark,
                    CardButtonLabel = "View Reports",
                    Actions = new()
                    {
                        new() { Label = "Reports", Route = "/finance/reports", Icon = Icons.Material.Filled.Assessment, Kind = ModuleActionKind.Report, PrimaryCardAction = true }
                    }
                }
            }
        };
    }
}
