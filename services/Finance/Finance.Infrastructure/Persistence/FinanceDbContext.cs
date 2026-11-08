using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// Finance Database Context (provider-agnostic base). Concrete provider-specific subclasses
/// (<see cref="FinanceSqliteDbContext"/> for demo persistence, <see cref="FinanceSqlServerDbContext"/>
/// for production) each carry their own EF Core migrations, since migrations are tied to a
/// specific provider and cannot be shared between SQLite and SQL Server.
/// </summary>
public abstract class FinanceDbContext : DbContext
{
    protected FinanceDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillLineItem> BillLineItems => Set<BillLineItem>();
    public DbSet<VendorPayment> VendorPayments => Set<VendorPayment>();
    public DbSet<CollectionActivity> CollectionActivities => Set<CollectionActivity>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<PayRun> PayRuns => Set<PayRun>();
    public DbSet<PayRunLine> PayRunLines => Set<PayRunLine>();
    public DbSet<ReceivedTimesheet> ReceivedTimesheets => Set<ReceivedTimesheet>();
    public DbSet<EmployeeWageRate> EmployeeWageRates => Set<EmployeeWageRate>();
    public DbSet<PayrollConfig> PayrollConfigs => Set<PayrollConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Invoice
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(50);
            entity.Property(i => i.CustomerName).IsRequired().HasMaxLength(200);
            entity.Property(i => i.CustomerEmail).HasMaxLength(255);
            entity.Property(i => i.SourceModule).HasMaxLength(50);
            entity.Property(i => i.SourceReferenceId).HasMaxLength(100);
            entity.Property(i => i.Status).IsRequired().HasConversion<string>();
            entity.Property(i => i.Currency).IsRequired().HasConversion<string>();
            entity.Property(i => i.Notes).HasMaxLength(2000);
            entity.Property(i => i.Terms).HasMaxLength(2000);
            entity.Ignore(i => i.Subtotal);
            entity.Ignore(i => i.TotalDiscount);
            entity.Ignore(i => i.TotalTax);
            entity.Ignore(i => i.Total);
            entity.Ignore(i => i.AmountPaid);
            entity.Ignore(i => i.BalanceDue);
            entity.Ignore(i => i.IsPaid);
            entity.Ignore(i => i.IsOverdue);
            entity.Ignore(i => i.Tags);
            entity.Ignore(i => i.CustomFields);
            entity.HasIndex(i => i.CompanyId);

            entity.HasMany(i => i.LineItems)
                  .WithOne()
                  .HasForeignKey(li => li.InvoiceId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(i => i.Payments)
                  .WithOne()
                  .HasForeignKey(p => p.InvoiceId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvoiceLineItem>(entity =>
        {
            entity.HasKey(li => li.Id);
            entity.Property(li => li.Description).IsRequired().HasMaxLength(500);
            entity.Property(li => li.ProductCategory).HasMaxLength(100);
            entity.Ignore(li => li.Subtotal);
            entity.Ignore(li => li.DiscountAmount);
            entity.Ignore(li => li.TaxableAmount);
            entity.Ignore(li => li.TaxAmount);
            entity.Ignore(li => li.LineTotal);
        });

        // Payment
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Currency).IsRequired().HasConversion<string>();
            entity.Property(p => p.Method).IsRequired().HasConversion<string>();
            entity.Property(p => p.Status).IsRequired().HasConversion<string>();
            entity.Property(p => p.TransactionReference).HasMaxLength(100);
            entity.Property(p => p.Notes).HasMaxLength(2000);
            entity.HasIndex(p => p.CompanyId);
        });

        // Bill
        modelBuilder.Entity<Bill>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.BillNumber).IsRequired().HasMaxLength(50);
            entity.Property(b => b.VendorName).IsRequired().HasMaxLength(200);
            entity.Property(b => b.VendorEmail).HasMaxLength(255);
            entity.Property(b => b.Status).IsRequired().HasConversion<string>();
            entity.Property(b => b.Currency).IsRequired().HasConversion<string>();
            entity.Property(b => b.Notes).HasMaxLength(2000);
            entity.Property(b => b.Terms).HasMaxLength(2000);
            entity.Ignore(b => b.Subtotal);
            entity.Ignore(b => b.TotalTax);
            entity.Ignore(b => b.Total);
            entity.Ignore(b => b.BalanceDue);
            entity.Ignore(b => b.IsPaid);
            entity.Ignore(b => b.IsOverdue);
            entity.HasIndex(b => b.CompanyId);

            entity.HasMany(b => b.LineItems)
                  .WithOne()
                  .HasForeignKey(li => li.BillId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BillLineItem>(entity =>
        {
            entity.HasKey(li => li.Id);
            entity.Property(li => li.Description).IsRequired().HasMaxLength(500);
            entity.Property(li => li.ExpenseCategory).HasMaxLength(100);
            entity.Ignore(li => li.LineSubtotal);
            entity.Ignore(li => li.LineTax);
            entity.Ignore(li => li.LineTotal);
        });

        // VendorPayment
        modelBuilder.Entity<VendorPayment>(entity =>
        {
            entity.HasKey(vp => vp.Id);
            entity.Property(vp => vp.Currency).IsRequired().HasConversion<string>();
            entity.Property(vp => vp.Method).IsRequired().HasConversion<string>();
            entity.Property(vp => vp.Status).IsRequired().HasConversion<string>();
            entity.Property(vp => vp.TransactionReference).HasMaxLength(100);
            entity.Property(vp => vp.Notes).HasMaxLength(2000);
            entity.HasIndex(vp => vp.CompanyId);
        });

        // CollectionActivity
        modelBuilder.Entity<CollectionActivity>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.InvoiceNumber).HasMaxLength(50);
            entity.Property(c => c.CustomerName).HasMaxLength(200);
            entity.Property(c => c.ActivityType).IsRequired().HasMaxLength(50);
            entity.Property(c => c.ContactMethod).HasMaxLength(50);
            entity.Property(c => c.ContactPerson).HasMaxLength(200);
            entity.Property(c => c.Notes).HasMaxLength(2000);
            entity.Property(c => c.Outcome).HasMaxLength(200);
            entity.Property(c => c.Status).IsRequired().HasMaxLength(50);
            entity.HasIndex(c => c.CompanyId);
        });

        // Account
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.AccountNumber).IsRequired().HasMaxLength(20);
            entity.Property(a => a.AccountName).IsRequired().HasMaxLength(200);
            entity.Property(a => a.AccountType).IsRequired().HasConversion<string>();
            entity.Property(a => a.Description).HasMaxLength(500);
            entity.HasIndex(a => a.CompanyId);
        });

        // JournalEntry / JournalLine
        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.HasKey(je => je.Id);
            entity.Property(je => je.EntryNumber).IsRequired().HasMaxLength(50);
            entity.Property(je => je.Description).IsRequired().HasMaxLength(500);
            entity.Property(je => je.Reference).HasMaxLength(100);
            entity.Property(je => je.Source).IsRequired().HasConversion<string>();
            entity.Property(je => je.Status).IsRequired().HasConversion<string>();
            entity.Property(je => je.CreatedBy).HasMaxLength(100);
            entity.Ignore(je => je.TotalDebits);
            entity.Ignore(je => je.TotalCredits);
            entity.HasIndex(je => je.CompanyId);

            entity.HasMany(je => je.Lines)
                  .WithOne()
                  .HasForeignKey(jl => jl.JournalEntryId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JournalLine>(entity =>
        {
            entity.HasKey(jl => jl.Id);
            entity.Property(jl => jl.AccountNumber).HasMaxLength(20);
            entity.Property(jl => jl.AccountName).HasMaxLength(200);
            entity.Property(jl => jl.Description).HasMaxLength(500);
        });

        // BankAccount / BankTransaction
        modelBuilder.Entity<BankAccount>(entity =>
        {
            entity.HasKey(ba => ba.Id);
            entity.Property(ba => ba.AccountName).IsRequired().HasMaxLength(200);
            entity.Property(ba => ba.AccountNumber).IsRequired().HasMaxLength(50);
            entity.Property(ba => ba.BankName).HasMaxLength(200);
            entity.Property(ba => ba.AccountType).HasMaxLength(50);
            entity.Property(ba => ba.Currency).HasMaxLength(10);
            entity.HasIndex(ba => ba.CompanyId);
        });

        modelBuilder.Entity<BankTransaction>(entity =>
        {
            entity.HasKey(bt => bt.Id);
            entity.Property(bt => bt.Description).IsRequired().HasMaxLength(500);
            entity.Property(bt => bt.Reference).HasMaxLength(100);
            entity.Property(bt => bt.Type).IsRequired().HasMaxLength(20);
            entity.Property(bt => bt.Category).HasMaxLength(100);
            entity.HasIndex(bt => bt.CompanyId);
            entity.HasIndex(bt => bt.BankAccountId);
        });

        // PayRun / PayRunLine
        modelBuilder.Entity<PayRun>(entity =>
        {
            entity.HasKey(pr => pr.Id);
            entity.Property(pr => pr.Status).IsRequired().HasConversion<string>();
            entity.Ignore(pr => pr.TotalHours);
            entity.Ignore(pr => pr.TotalGrossPay);
            entity.Ignore(pr => pr.TotalTaxes);
            entity.Ignore(pr => pr.TotalDeductions);
            entity.Ignore(pr => pr.TotalNetPay);
            entity.Ignore(pr => pr.EmployeeCount);
            entity.HasIndex(pr => pr.CompanyId);

            entity.HasMany(pr => pr.Lines)
                  .WithOne()
                  .HasForeignKey(l => l.PayRunId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PayRunLine>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.EmployeeId).IsRequired().HasMaxLength(100);
            entity.Property(l => l.EmployeeName).HasMaxLength(200);
            entity.Property(l => l.TimesheetIds).HasConversion(
                v => string.Join(',', v),
                v => v.Length == 0 ? new List<string>() : v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList());
        });

        // ReceivedTimesheet
        modelBuilder.Entity<ReceivedTimesheet>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.SourceTimesheetId).IsRequired().HasMaxLength(100);
            entity.Property(t => t.EmployeeId).IsRequired().HasMaxLength(100);
            entity.Property(t => t.EmployeeName).HasMaxLength(200);
            entity.HasIndex(t => t.SourceTimesheetId).IsUnique();
            entity.HasIndex(t => t.CompanyId);
        });

        // EmployeeWageRate
        modelBuilder.Entity<EmployeeWageRate>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.EmployeeId).IsRequired().HasMaxLength(100);
            entity.HasIndex(w => new { w.CompanyId, w.EmployeeId }).IsUnique();
        });

        // PayrollConfig
        modelBuilder.Entity<PayrollConfig>(entity =>
        {
            entity.HasKey(c => c.CompanyId);
        });
    }
}
