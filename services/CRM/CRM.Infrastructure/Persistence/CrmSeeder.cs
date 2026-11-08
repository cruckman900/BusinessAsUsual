using BusinessAsUsual.Infrastructure.SeedData;
using CRM.Domain.Entities;
using CRM.Domain.Enums;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// Dev/demo-only seed data for the CRM module. Populates leads, customers, opportunities,
/// activities, and email templates so the demo tenant has working data everywhere without
/// requiring manual entry. Idempotent - safe to call on every startup.
/// Follows the same instantiable-seeder shape as Finance.API.Seeding.FinanceSeeder.
/// Lives in CRM.Infrastructure (rather than CRM.API) so both CRM.API and the shell host
/// (BusinessAsUsual.Web, which embeds CRM.Web components) can reuse the same seed logic.
/// </summary>
public class CrmSeeder : IModuleSeeder<CrmDbContext>
{
    private readonly CrmDbContext _context;

    public CrmSeeder(CrmDbContext context)
    {
        _context = context;
    }

    Task IModuleSeeder<CrmDbContext>.SeedAsync(CrmDbContext context) => SeedAsync();

    public async Task SeedAsync()
    {
        var context = _context;
        if (context.Leads.Any()) return; // Already seeded

        var companyId = DemoTenant.CompanyId;
        var now = DateTime.UtcNow;

        // === CUSTOMERS ===
        var techCorp = new Customer
        {
            CompanyId = companyId,
            Name = "TechCorp International",
            CompanyName = "TechCorp",
            Email = "contact@techcorp.com",
            Phone = "555-1001",
            Industry = "Technology",
            EmployeeCount = 500,
            AnnualRevenue = 50000000,
            CustomerSegment = "Enterprise",
            CustomerStatus = "Active",
            LifetimeValue = 450000,
            CreatedDate = now.AddDays(-120),
            PrimaryContactName = "Sarah Johnson",
            PrimaryContactEmail = "sarah.johnson@techcorp.com",
            PrimaryContactPhone = "555-1001",
            PrimaryContactTitle = "VP of Operations",
            BillingAddressLine1 = "500 Enterprise Way",
            BillingCity = "San Francisco",
        };

        var innovate = new Customer
        {
            CompanyId = companyId,
            Name = "Innovate Inc",
            CompanyName = "Innovate Inc",
            Email = "contact@innovate.com",
            Phone = "555-1002",
            Industry = "Consulting",
            EmployeeCount = 120,
            AnnualRevenue = 12000000,
            CustomerSegment = "Mid-Market",
            CustomerStatus = "Active",
            LifetimeValue = 210000,
            CreatedDate = now.AddDays(-95),
            PrimaryContactName = "Michael Chen",
            PrimaryContactEmail = "m.chen@innovate.com",
            PrimaryContactTitle = "Managing Partner",
        };

        var enterpriseSolutions = new Customer
        {
            CompanyId = companyId,
            Name = "Enterprise Solutions",
            CompanyName = "Enterprise Solutions",
            Email = "contact@enterprise.com",
            Phone = "555-1004",
            Industry = "Software",
            EmployeeCount = 800,
            AnnualRevenue = 80000000,
            CustomerSegment = "Enterprise",
            CustomerStatus = "Active",
            LifetimeValue = 250000,
            CreatedDate = now.AddDays(-150),
            PrimaryContactName = "Emily Davis",
            PrimaryContactEmail = "emily.d@enterprise.com",
            PrimaryContactTitle = "Director",
        };

        context.Customers.AddRange(techCorp, innovate, enterpriseSolutions);

        // === LEADS ===
        var leadSmith = new Lead
        {
            CompanyId = companyId,
            FirstName = "John",
            LastName = "Smith",
            Email = "john.smith@techcorp.com",
            Company = "TechCorp",
            JobTitle = "CTO",
            Status = LeadStatus.Qualified,
            Source = LeadSource.Website,
            EstimatedValue = 50000,
            Phone = "555-0101",
            CreatedDate = now.AddDays(-45),
        };

        var leadJohnson = new Lead
        {
            CompanyId = companyId,
            FirstName = "Sarah",
            LastName = "Johnson",
            Email = "sarah.j@innovate.com",
            Company = "Innovate Inc",
            JobTitle = "VP Sales",
            Status = LeadStatus.Contacted,
            Source = LeadSource.Referral,
            EstimatedValue = 75000,
            Phone = "555-0102",
            CreatedDate = now.AddDays(-30),
        };

        var leadChen = new Lead
        {
            CompanyId = companyId,
            FirstName = "Michael",
            LastName = "Chen",
            Email = "m.chen@startupco.io",
            Company = "StartupCo",
            JobTitle = "Founder",
            Status = LeadStatus.New,
            Source = LeadSource.SocialMedia,
            EstimatedValue = 25000,
            Phone = "555-0103",
            CreatedDate = now.AddDays(-15),
        };

        var leadDavis = new Lead
        {
            CompanyId = companyId,
            FirstName = "Emily",
            LastName = "Davis",
            Email = "emily.d@enterprise.com",
            Company = "Enterprise Solutions",
            JobTitle = "Director",
            Status = LeadStatus.Qualified,
            Source = LeadSource.EmailCampaign,
            EstimatedValue = 100000,
            Phone = "555-0104",
            CreatedDate = now.AddDays(-60),
        };

        var leadMartinez = new Lead
        {
            CompanyId = companyId,
            FirstName = "Robert",
            LastName = "Martinez",
            Email = "r.martinez@techstart.io",
            Company = "TechStart",
            JobTitle = "CEO",
            Status = LeadStatus.Converted,
            Source = LeadSource.Referral,
            EstimatedValue = 65000,
            Phone = "555-0107",
            CreatedDate = now.AddDays(-90),
            ConvertedDate = now.AddDays(-30),
        };

        context.Leads.AddRange(leadSmith, leadJohnson, leadChen, leadDavis, leadMartinez);

        // === OPPORTUNITIES ===
        var oppLicense = new Opportunity
        {
            CompanyId = companyId,
            Name = "TechCorp Enterprise License",
            CustomerId = techCorp.Id,
            Stage = OpportunityStage.Proposal,
            Amount = 150000,
            Probability = 75,
            ExpectedCloseDate = now.AddDays(15),
            CreatedDate = now.AddDays(-40),
        };

        var oppConsulting = new Opportunity
        {
            CompanyId = companyId,
            Name = "Innovate Inc Consulting",
            CustomerId = innovate.Id,
            Stage = OpportunityStage.Negotiation,
            Amount = 85000,
            Probability = 80,
            ExpectedCloseDate = now.AddDays(7),
            CreatedDate = now.AddDays(-25),
        };

        var oppPlatform = new Opportunity
        {
            CompanyId = companyId,
            Name = "Enterprise Solutions Platform",
            CustomerId = enterpriseSolutions.Id,
            Stage = OpportunityStage.ClosedWon,
            Amount = 250000,
            Probability = 100,
            ExpectedCloseDate = now.AddDays(-5),
            ActualCloseDate = now.AddDays(-5),
            CreatedDate = now.AddDays(-60),
        };

        var oppMigration = new Opportunity
        {
            CompanyId = companyId,
            Name = "BigCorp Cloud Migration",
            CustomerId = techCorp.Id,
            LeadId = leadSmith.Id,
            Stage = OpportunityStage.Qualification,
            Amount = 180000,
            Probability = 40,
            ExpectedCloseDate = now.AddDays(20),
            CreatedDate = now.AddDays(-35),
        };

        context.Opportunities.AddRange(oppLicense, oppConsulting, oppPlatform, oppMigration);

        // === ACTIVITIES ===
        context.Activities.AddRange(
            new Activity
            {
                CompanyId = companyId,
                Type = ActivityType.Call,
                Subject = "Discovery call with John Smith",
                LeadId = leadSmith.Id,
                ActivityDate = now.AddDays(-5),
                IsCompleted = true,
                CompletedDate = now.AddDays(-5),
                Outcome = "Positive - moving to proposal",
                CreatedDate = now.AddDays(-5),
            },
            new Activity
            {
                CompanyId = companyId,
                Type = ActivityType.Email,
                Subject = "Sent proposal to Innovate Inc",
                OpportunityId = oppConsulting.Id,
                ActivityDate = now.AddDays(-3),
                IsCompleted = true,
                CompletedDate = now.AddDays(-3),
                CreatedDate = now.AddDays(-3),
            },
            new Activity
            {
                CompanyId = companyId,
                Type = ActivityType.Meeting,
                Subject = "Follow-up meeting with TechCorp",
                OpportunityId = oppLicense.Id,
                CustomerId = techCorp.Id,
                ActivityDate = now.AddDays(2),
                DueDate = now.AddDays(2),
                IsCompleted = false,
                CreatedDate = now.AddDays(-2),
            },
            new Activity
            {
                CompanyId = companyId,
                Type = ActivityType.Task,
                Subject = "Prepare contract for Enterprise Solutions",
                CustomerId = enterpriseSolutions.Id,
                OpportunityId = oppPlatform.Id,
                ActivityDate = now.AddDays(-6),
                DueDate = now.AddDays(-4),
                IsCompleted = true,
                CompletedDate = now.AddDays(-5),
                CreatedDate = now.AddDays(-6),
            }
        );

        // === EMAIL TEMPLATES ===
        context.EmailTemplates.AddRange(
            new EmailTemplate
            {
                CompanyId = companyId,
                Name = "Initial Follow-up",
                Category = "Follow-up",
                Subject = "Great connecting, {{ContactName}}",
                Body = "Hi {{ContactName}},\n\nThank you for taking the time to chat today. I'm excited about the opportunity to help {{CompanyName}} reach its goals.\n\nI'll follow up shortly with next steps. In the meantime, feel free to reach out with any questions.\n\nBest regards,\n{{SenderName}}",
                IsActive = true,
                CreatedDate = now.AddDays(-30),
            },
            new EmailTemplate
            {
                CompanyId = companyId,
                Name = "Proposal Delivery",
                Category = "Proposal",
                Subject = "Your proposal for {{OpportunityName}}",
                Body = "Hi {{ContactName}},\n\nPlease find attached our proposal for {{OpportunityName}}, valued at {{Amount}}.\n\nWe've tailored this to the priorities we discussed with {{CompanyName}}. I'd love to walk you through it — are you available this week?\n\nWarm regards,\n{{SenderName}}",
                IsActive = true,
                CreatedDate = now.AddDays(-25),
            },
            new EmailTemplate
            {
                CompanyId = companyId,
                Name = "Check-in / Nurture",
                Category = "Follow-up",
                Subject = "Checking in, {{ContactName}}",
                Body = "Hi {{ContactName}},\n\nI wanted to check in and see how things are going at {{CompanyName}}. Is there anything I can help with as you evaluate your options?\n\nHappy to jump on a quick call whenever it's convenient.\n\nBest,\n{{SenderName}}",
                IsActive = true,
                CreatedDate = now.AddDays(-20),
            },
            new EmailTemplate
            {
                CompanyId = companyId,
                Name = "Meeting Request",
                Category = "Scheduling",
                Subject = "Time to connect about {{OpportunityName}}?",
                Body = "Hi {{ContactName}},\n\nI'd like to schedule 30 minutes to discuss {{OpportunityName}} and how we can support {{CompanyName}}.\n\nWould any of these times work for you? I'm flexible to fit your schedule.\n\nThanks,\n{{SenderName}}",
                IsActive = true,
                CreatedDate = now.AddDays(-15),
            },
            new EmailTemplate
            {
                CompanyId = companyId,
                Name = "Thank You / Closed Won",
                Category = "Closing",
                Subject = "Welcome aboard, {{ContactName}}!",
                Body = "Hi {{ContactName}},\n\nThank you for choosing us! We're thrilled to partner with {{CompanyName}} and can't wait to get started.\n\nYour dedicated team will reach out shortly to kick things off.\n\nWelcome aboard,\n{{SenderName}}",
                IsActive = true,
                CreatedDate = now.AddDays(-10),
            }
        );

        await context.SaveChangesAsync();
    }
}
