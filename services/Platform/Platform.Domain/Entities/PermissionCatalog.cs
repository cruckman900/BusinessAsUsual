namespace Platform.Domain.Entities;

/// <summary>
/// Central catalog of fine-grained, namespaced permission names (<c>Module.Resource.Action</c>)
/// used throughout the system. Referenced by both the EF seed data (<c>PlatformDbContext</c>)
/// and API authorization policies (<c>[Authorize(Policy = "Permission:" + PermissionCatalog.Finance.PayrollApprove)]</c>),
/// so permission names are never "magic strings" duplicated across the codebase.
/// </summary>
public static class PermissionCatalog
{
    public static class Platform
    {
        public const string UsersCreate = "Platform.Users.Create";
        public const string UsersRead = "Platform.Users.Read";
        public const string UsersUpdate = "Platform.Users.Update";
        public const string UsersDelete = "Platform.Users.Delete";
        public const string RolesCreate = "Platform.Roles.Create";
        public const string RolesRead = "Platform.Roles.Read";
        public const string RolesUpdate = "Platform.Roles.Update";
        public const string RolesDelete = "Platform.Roles.Delete";
        public const string PermissionsRead = "Platform.Permissions.Read";
        public const string PermissionsAssign = "Platform.Permissions.Assign";
        public const string AuditLogsRead = "Platform.AuditLogs.Read";
        public const string CompanySettingsUpdate = "Platform.CompanySettings.Update";
    }

    public static class Finance
    {
        public const string ReceivablesRead = "Finance.Receivables.Read";
        public const string ReceivablesManage = "Finance.Receivables.Manage";
        public const string PayablesRead = "Finance.Payables.Read";
        public const string PayablesManage = "Finance.Payables.Manage";
        public const string PaymentsRead = "Finance.Payments.Read";
        public const string PaymentsRecord = "Finance.Payments.Record";
        public const string PayrollRead = "Finance.Payroll.Read";
        public const string PayrollRun = "Finance.Payroll.Run";
        public const string PayrollApprove = "Finance.Payroll.Approve";
        public const string ReportsRead = "Finance.Reports.Read";
        public const string GeneralLedgerRead = "Finance.GeneralLedger.Read";
        public const string GeneralLedgerManage = "Finance.GeneralLedger.Manage";
    }

    public static class HR
    {
        public const string EmployeesRead = "HR.Employees.Read";
        public const string EmployeesManage = "HR.Employees.Manage";
        public const string TimesheetsRead = "HR.Timesheets.Read";
        public const string TimesheetsSubmit = "HR.Timesheets.Submit";
        public const string TimesheetsApprove = "HR.Timesheets.Approve";
        public const string TimeClockPunch = "HR.TimeClock.Punch";
        public const string OnboardingManage = "HR.Onboarding.Manage";
        public const string BenefitsManage = "HR.Benefits.Manage";
    }

    public static class Sales
    {
        public const string OpportunitiesRead = "Sales.Opportunities.Read";
        public const string OpportunitiesManage = "Sales.Opportunities.Manage";
        public const string QuotesRead = "Sales.Quotes.Read";
        public const string QuotesManage = "Sales.Quotes.Manage";
        public const string OrdersRead = "Sales.Orders.Read";
        public const string OrdersManage = "Sales.Orders.Manage";
        public const string ReportsRead = "Sales.Reports.Read";
    }

    public static class CRM
    {
        public const string ContactsRead = "CRM.Contacts.Read";
        public const string ContactsManage = "CRM.Contacts.Manage";
        public const string LeadsRead = "CRM.Leads.Read";
        public const string LeadsManage = "CRM.Leads.Manage";
        public const string CampaignsManage = "CRM.Campaigns.Manage";
    }

    public static class Inventory
    {
        public const string ItemsRead = "Inventory.Items.Read";
        public const string ItemsManage = "Inventory.Items.Manage";
        public const string StockAdjust = "Inventory.Stock.Adjust";
        public const string PurchaseOrdersRead = "Inventory.PurchaseOrders.Read";
        public const string PurchaseOrdersManage = "Inventory.PurchaseOrders.Manage";
    }

    public static class LMS
    {
        public const string CoursesRead = "LMS.Courses.Read";
        public const string CoursesManage = "LMS.Courses.Manage";
        public const string EnrollmentsManage = "LMS.Enrollments.Manage";
        public const string ReportsRead = "LMS.Reports.Read";
    }
}
