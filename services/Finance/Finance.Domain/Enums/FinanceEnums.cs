namespace Finance.Domain.Enums;

public enum InvoiceStatus
{
    Draft,
    Sent,
    PartiallyPaid,
    Paid,
    Overdue,
    Cancelled,
    Refunded
}

public enum BillStatus
{
    Draft,
    Received,
    PartiallyPaid,
    Paid,
    Overdue,
    Cancelled
}

public enum PaymentMethod
{
    Unknown,
    CreditCard,
    BankTransfer,
    Cash,
    Check,
    PayPal,
    Other
}

public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
    Refunded
}

public enum Currency
{
    USD,
    EUR,
    GBP,
    CAD,
    AUD
}

public enum AccountType
{
    Asset,
    Liability,
    Equity,
    Revenue,
    Expense
}

public enum JournalEntrySource
{
    Manual,
    Invoice,
    Bill,
    Payment,
    VendorPayment,
    Payroll,
    BankReconciliation,
    Adjustment
}

public enum JournalEntryStatus
{
    Draft,
    Posted,
    Void
}

