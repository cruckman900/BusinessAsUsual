using CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// CRM Database Context (provider-agnostic base). Concrete provider-specific subclasses
/// (<see cref="CrmSqliteDbContext"/> for demo persistence, <see cref="CrmSqlServerDbContext"/>
/// for production) each carry their own EF Core migrations, since migrations are tied to a
/// specific provider and cannot be shared between SQLite and SQL Server.
/// </summary>
public abstract class CrmDbContext : DbContext
{
    protected CrmDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Lead
        modelBuilder.Entity<Lead>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(l => l.LastName).IsRequired().HasMaxLength(100);
            entity.Property(l => l.Email).IsRequired().HasMaxLength(255);
            entity.Property(l => l.Phone).HasMaxLength(50);
            entity.Property(l => l.Company).HasMaxLength(200);
            entity.Property(l => l.JobTitle).HasMaxLength(150);
            entity.Property(l => l.Status).IsRequired().HasConversion<string>();
            entity.Property(l => l.Source).IsRequired().HasConversion<string>();
            entity.Ignore(l => l.FullName);
            entity.Ignore(l => l.CustomFields);
            entity.Ignore(l => l.Tags);
            entity.HasIndex(l => l.CompanyId);

            entity.HasMany(l => l.Activities)
                  .WithOne(a => a.Lead)
                  .HasForeignKey(a => a.LeadId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(l => l.Notes)
                  .WithOne(n => n.Lead)
                  .HasForeignKey(n => n.LeadId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Opportunity
        modelBuilder.Entity<Opportunity>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Name).IsRequired().HasMaxLength(200);
            entity.Property(o => o.Stage).IsRequired().HasConversion<string>();
            entity.Property(o => o.LostReason).HasMaxLength(500);
            entity.Property(o => o.CompetitorName).HasMaxLength(200);
            entity.Property(o => o.ProductCategory).HasMaxLength(100);
            entity.Property(o => o.ProductDescription).HasMaxLength(500);
            entity.Ignore(o => o.IsWon);
            entity.Ignore(o => o.IsLost);
            entity.Ignore(o => o.IsClosed);
            entity.Ignore(o => o.DaysInStage);
            entity.Ignore(o => o.CustomFields);
            entity.Ignore(o => o.Tags);
            entity.HasIndex(o => o.CompanyId);

            entity.HasOne(o => o.Customer)
                  .WithMany(c => c.Opportunities)
                  .HasForeignKey(o => o.CustomerId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(o => o.Lead)
                  .WithMany()
                  .HasForeignKey(o => o.LeadId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(o => o.Activities)
                  .WithOne(a => a.Opportunity)
                  .HasForeignKey(a => a.OpportunityId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(o => o.Notes)
                  .WithOne(n => n.Opportunity)
                  .HasForeignKey(n => n.OpportunityId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Customer
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Email).IsRequired().HasMaxLength(255);
            entity.Property(c => c.CompanyName).HasMaxLength(200);
            entity.Property(c => c.Industry).HasMaxLength(100);
            entity.Property(c => c.CustomerSegment).HasMaxLength(50);
            entity.Property(c => c.CustomerStatus).HasMaxLength(50);
            entity.Ignore(c => c.CustomFields);
            entity.Ignore(c => c.Tags);
            entity.HasIndex(c => c.CompanyId);

            entity.HasMany(c => c.Activities)
                  .WithOne(a => a.Customer)
                  .HasForeignKey(a => a.CustomerId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(c => c.Notes)
                  .WithOne(n => n.Customer)
                  .HasForeignKey(n => n.CustomerId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Activity
        modelBuilder.Entity<Activity>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Type).IsRequired().HasConversion<string>();
            entity.Property(a => a.Priority).IsRequired().HasConversion<string>();
            entity.Property(a => a.Subject).IsRequired().HasMaxLength(300);
            entity.Property(a => a.Outcome).HasMaxLength(1000);
            entity.Property(a => a.NextSteps).HasMaxLength(1000);
            entity.HasIndex(a => a.CompanyId);
        });

        // Note
        modelBuilder.Entity<Note>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
            entity.Property(n => n.Content).IsRequired().HasMaxLength(4000);
            entity.HasIndex(n => n.CompanyId);
        });

        // EmailTemplate
        modelBuilder.Entity<EmailTemplate>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Category).IsRequired().HasMaxLength(100);
            entity.Property(t => t.Subject).IsRequired().HasMaxLength(300);
            entity.Property(t => t.Body).IsRequired().HasMaxLength(4000);
            entity.HasIndex(t => t.CompanyId);
        });
    }
}
