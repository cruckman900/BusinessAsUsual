using BusinessAsUsual.Infrastructure.SeedData;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Persistence;

namespace Finance.API.Seeding;

/// <summary>
/// Dev/demo-only seed data for the Finance module. Populates invoices, payments, bills,
/// vendor payments, collection activities, a starter chart of accounts with sample journal
/// entries, bank accounts/transactions, and payroll config (default wage/tax/deduction rates
/// plus a couple of per-employee overrides) so the demo tenant has working data everywhere
/// without requiring manual entry. Idempotent - safe to call on every startup.
/// Follows the same instantiable-seeder shape as HR.API.Seeding.HRSeeder,
/// Sales.API.Seeding.SalesSeeder, and Inventory.API.Seeding.InventorySeeder.
/// </summary>
public class FinanceSeeder : IModuleSeeder<FinanceDbContext>
{
    private readonly FinanceDbContext _context;

    public FinanceSeeder(FinanceDbContext context)
    {
        _context = context;
    }

    Task IModuleSeeder<FinanceDbContext>.SeedAsync(FinanceDbContext context) => SeedAsync();

    public async Task SeedAsync()
    {
        var context = _context;
        if (context.Invoices.Any()) return; // Already seeded

        var companyId = DemoTenant.CompanyId;

        // === INVOICES + PAYMENTS ===
        var inv1 = new Invoice
        {
            CompanyId = companyId,
            InvoiceNumber = "INV-1001",
            CustomerName = "Acme Corporation",
            CustomerEmail = "billing@acme.example",
            Status = InvoiceStatus.Sent,
            IssueDate = DateTime.UtcNow.AddDays(-20),
            DueDate = DateTime.UtcNow.AddDays(10),
            SentDate = DateTime.UtcNow.AddDays(-20),
        };
        inv1.LineItems.Add(new InvoiceLineItem { InvoiceId = inv1.Id, Description = "Consulting services", Quantity = 40, UnitPrice = 150m, TaxPercent = 8m });

        var inv2 = new Invoice
        {
            CompanyId = companyId,
            InvoiceNumber = "INV-1002",
            CustomerName = "Globex LLC",
            CustomerEmail = "ap@globex.example",
            Status = InvoiceStatus.Paid,
            IssueDate = DateTime.UtcNow.AddDays(-45),
            DueDate = DateTime.UtcNow.AddDays(-15),
            SentDate = DateTime.UtcNow.AddDays(-45),
            PaidDate = DateTime.UtcNow.AddDays(-18),
        };
        inv2.LineItems.Add(new InvoiceLineItem { InvoiceId = inv2.Id, Description = "Annual license", Quantity = 1, UnitPrice = 12000m, TaxPercent = 8m });

        var inv3 = new Invoice
        {
            CompanyId = companyId,
            InvoiceNumber = "INV-1003",
            CustomerName = "Initech",
            CustomerEmail = "accounts@initech.example",
            Status = InvoiceStatus.Overdue,
            IssueDate = DateTime.UtcNow.AddDays(-60),
            DueDate = DateTime.UtcNow.AddDays(-30),
            SentDate = DateTime.UtcNow.AddDays(-60),
        };
        inv3.LineItems.Add(new InvoiceLineItem { InvoiceId = inv3.Id, Description = "Support retainer", Quantity = 6, UnitPrice = 500m, TaxPercent = 8m });

        context.Invoices.AddRange(inv1, inv2, inv3);

        context.Payments.Add(new Payment
        {
            CompanyId = companyId,
            InvoiceId = inv2.Id,
            CustomerId = inv2.CustomerId,
            Amount = inv2.Total,
            Method = PaymentMethod.BankTransfer,
            Status = PaymentStatus.Completed,
            PaymentDate = DateTime.UtcNow.AddDays(-18),
            ProcessedDate = DateTime.UtcNow.AddDays(-18),
            TransactionReference = "TXN-SEED-0001"
        });

        // === BILLS (AP) + VENDOR PAYMENTS ===
        var bill1 = new Bill
        {
            CompanyId = companyId,
            BillNumber = "BILL-2001",
            VendorName = "Office Supplies Co",
            Status = BillStatus.Received,
            BillDate = DateTime.UtcNow.AddDays(-25),
            DueDate = DateTime.UtcNow.AddDays(5),
        };
        bill1.LineItems.Add(new BillLineItem { BillId = bill1.Id, Description = "Office supplies", Quantity = 1, UnitPrice = 850m, TaxPercent = 8m, ExpenseCategory = "Office Supplies Expense" });

        var bill2 = new Bill
        {
            CompanyId = companyId,
            BillNumber = "BILL-2002",
            VendorName = "City Power & Utilities",
            Status = BillStatus.Paid,
            BillDate = DateTime.UtcNow.AddDays(-40),
            DueDate = DateTime.UtcNow.AddDays(-10),
            PaidDate = DateTime.UtcNow.AddDays(-12),
            AmountPaid = 1200m,
        };
        bill2.LineItems.Add(new BillLineItem { BillId = bill2.Id, Description = "Monthly utilities", Quantity = 1, UnitPrice = 1200m, ExpenseCategory = "Utilities Expense" });

        context.Bills.AddRange(bill1, bill2);

        context.VendorPayments.Add(new VendorPayment
        {
            CompanyId = companyId,
            BillId = bill2.Id,
            VendorName = bill2.VendorName,
            Amount = bill2.AmountPaid,
            Method = PaymentMethod.BankTransfer,
            Status = PaymentStatus.Completed,
            PaymentDate = DateTime.UtcNow.AddDays(-12),
            TransactionReference = "TXN-SEED-AP-0001"
        });

        // === COLLECTION ACTIVITY (AR) ===
        context.CollectionActivities.Add(new CollectionActivity
        {
            CompanyId = companyId,
            InvoiceId = inv3.Id,
            InvoiceNumber = inv3.InvoiceNumber,
            CustomerName = inv3.CustomerName,
            ActivityType = "Phone Call",
            ActivityDate = DateTime.UtcNow.AddDays(-5),
            ContactMethod = "Phone",
            ContactPerson = "AP Department",
            Notes = "Customer promised payment by end of month.",
            Outcome = "Promise to Pay",
            PromisedPaymentDate = DateTime.UtcNow.AddDays(10),
            PromisedAmount = inv3.Total,
            Status = "Open"
        });

        // === CHART OF ACCOUNTS ===
        var cash = new Account { CompanyId = companyId, AccountNumber = "1000", AccountName = "Cash", AccountType = AccountType.Asset, Balance = 50000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var ar = new Account { CompanyId = companyId, AccountNumber = "1100", AccountName = "Accounts Receivable", AccountType = AccountType.Asset, Balance = 25000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var inventory = new Account { CompanyId = companyId, AccountNumber = "1200", AccountName = "Inventory", AccountType = AccountType.Asset, Balance = 15000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var equipment = new Account { CompanyId = companyId, AccountNumber = "1500", AccountName = "Equipment", AccountType = AccountType.Asset, Balance = 30000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var accumDep = new Account { CompanyId = companyId, AccountNumber = "1510", AccountName = "Accumulated Depreciation - Equipment", AccountType = AccountType.Asset, Balance = -5000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };

        var ap = new Account { CompanyId = companyId, AccountNumber = "2000", AccountName = "Accounts Payable", AccountType = AccountType.Liability, Balance = 12000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var accrued = new Account { CompanyId = companyId, AccountNumber = "2100", AccountName = "Accrued Expenses", AccountType = AccountType.Liability, Balance = 3000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var longTermDebt = new Account { CompanyId = companyId, AccountNumber = "2500", AccountName = "Long-term Debt", AccountType = AccountType.Liability, Balance = 20000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };

        var ownersCapital = new Account { CompanyId = companyId, AccountNumber = "3000", AccountName = "Owner's Capital", AccountType = AccountType.Equity, Balance = 75000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var retainedEarnings = new Account { CompanyId = companyId, AccountNumber = "3900", AccountName = "Retained Earnings", AccountType = AccountType.Equity, Balance = 5000, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };

        var salesRevenue = new Account { CompanyId = companyId, AccountNumber = "4000", AccountName = "Sales Revenue", AccountType = AccountType.Revenue, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var serviceRevenue = new Account { CompanyId = companyId, AccountNumber = "4100", AccountName = "Service Revenue", AccountType = AccountType.Revenue, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };

        var cogs = new Account { CompanyId = companyId, AccountNumber = "5000", AccountName = "Cost of Goods Sold", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var salariesExpense = new Account { CompanyId = companyId, AccountNumber = "6000", AccountName = "Salaries Expense", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var rentExpense = new Account { CompanyId = companyId, AccountNumber = "6100", AccountName = "Rent Expense", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var utilitiesExpense = new Account { CompanyId = companyId, AccountNumber = "6200", AccountName = "Utilities Expense", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var officeSuppliesExpense = new Account { CompanyId = companyId, AccountNumber = "6300", AccountName = "Office Supplies Expense", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };
        var depreciationExpense = new Account { CompanyId = companyId, AccountNumber = "6400", AccountName = "Depreciation Expense", AccountType = AccountType.Expense, Balance = 0, IsActive = true, CreatedDate = DateTime.UtcNow.AddMonths(-6) };

        context.Accounts.AddRange(
            cash, ar, inventory, equipment, accumDep,
            ap, accrued, longTermDebt,
            ownersCapital, retainedEarnings,
            salesRevenue, serviceRevenue,
            cogs, salariesExpense, rentExpense, utilitiesExpense, officeSuppliesExpense, depreciationExpense);

        // Assign IDs so journal entries below can reference them before SaveChanges.
        await context.SaveChangesAsync();

        // === SAMPLE JOURNAL ENTRIES ===
        var je1 = new JournalEntry
        {
            CompanyId = companyId,
            EntryNumber = "JE-001",
            EntryDate = DateTime.UtcNow.AddDays(-10),
            Description = "Record sales revenue",
            Reference = inv1.InvoiceNumber,
            Source = JournalEntrySource.Invoice,
            Status = JournalEntryStatus.Posted,
            CreatedBy = "System",
            CreatedDate = DateTime.UtcNow.AddDays(-10),
            PostedDate = DateTime.UtcNow.AddDays(-10)
        };
        je1.Lines.Add(new JournalLine { LineNumber = 1, AccountId = ar.Id, AccountNumber = ar.AccountNumber, AccountName = ar.AccountName, DebitAmount = 5000, CreditAmount = 0, Description = $"Invoice #{inv1.InvoiceNumber}" });
        je1.Lines.Add(new JournalLine { LineNumber = 2, AccountId = salesRevenue.Id, AccountNumber = salesRevenue.AccountNumber, AccountName = salesRevenue.AccountName, DebitAmount = 0, CreditAmount = 5000, Description = "Sales revenue" });

        var je2 = new JournalEntry
        {
            CompanyId = companyId,
            EntryNumber = "JE-002",
            EntryDate = DateTime.UtcNow,
            Description = "Record monthly rent",
            Reference = "RENT-CURRENT",
            Source = JournalEntrySource.Manual,
            Status = JournalEntryStatus.Draft,
            CreatedBy = "System",
            CreatedDate = DateTime.UtcNow
        };
        je2.Lines.Add(new JournalLine { LineNumber = 1, AccountId = rentExpense.Id, AccountNumber = rentExpense.AccountNumber, AccountName = rentExpense.AccountName, DebitAmount = 2500, CreditAmount = 0, Description = "Monthly rent" });
        je2.Lines.Add(new JournalLine { LineNumber = 2, AccountId = cash.Id, AccountNumber = cash.AccountNumber, AccountName = cash.AccountName, DebitAmount = 0, CreditAmount = 2500, Description = "Rent payment" });

        context.JournalEntries.AddRange(je1, je2);

        // === BANKING ===
        var operatingAccount = new BankAccount
        {
            CompanyId = companyId,
            AccountName = "Operating Account",
            AccountNumber = "****4821",
            BankName = "First National Bank",
            AccountType = "Checking",
            Currency = "USD",
            CurrentBalance = 47500m,
            AvailableBalance = 47500m,
            IsActive = true,
            CreatedDate = DateTime.UtcNow.AddMonths(-6),
            LastReconciledDate = DateTime.UtcNow.AddDays(-15)
        };

        context.BankAccounts.Add(operatingAccount);
        await context.SaveChangesAsync();

        context.BankTransactions.AddRange(
            new BankTransaction
            {
                CompanyId = companyId,
                BankAccountId = operatingAccount.Id,
                TransactionDate = DateTime.UtcNow.AddDays(-18),
                Description = "Globex LLC payment received",
                Amount = inv2.Total,
                Type = "Credit",
                RunningBalance = 47500m,
                Category = "Customer Payment",
                IsReconciled = true,
                MatchedToInvoiceId = inv2.Id
            },
            new BankTransaction
            {
                CompanyId = companyId,
                BankAccountId = operatingAccount.Id,
                TransactionDate = DateTime.UtcNow.AddDays(-12),
                Description = "City Power & Utilities payment",
                Amount = -bill2.AmountPaid,
                Type = "Debit",
                RunningBalance = 47500m - bill2.AmountPaid,
                Category = "Vendor Payment",
                IsReconciled = true,
                MatchedToBillId = bill2.Id
            });

        // === PAYROLL CONFIG + EMPLOYEE WAGES ===
        context.PayrollConfigs.Add(new PayrollConfig
        {
            CompanyId = companyId,
            DefaultHourlyRate = 25m,
            TaxRate = 0.20m,
            DeductionRate = 0.05m
        });

        context.EmployeeWageRates.AddRange(
            new EmployeeWageRate { CompanyId = companyId, EmployeeId = "admin", HourlyRate = 40m },
            new EmployeeWageRate { CompanyId = companyId, EmployeeId = "EMP-0001", HourlyRate = 30m });

        await context.SaveChangesAsync();
    }
}
