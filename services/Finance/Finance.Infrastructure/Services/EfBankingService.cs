using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfBankingService : IBankingService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfBankingService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<BankAccount> ScopedAccounts => _db.BankAccounts.Where(a => a.CompanyId == _tenant.CompanyId);
    private IQueryable<BankTransaction> ScopedTransactions => _db.BankTransactions.Where(t => t.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<BankAccountDto>> GetAllBankAccountsAsync()
        => (await ScopedAccounts.ToListAsync()).Select(ToDto);

    public async Task<BankAccountDto?> GetBankAccountByIdAsync(string id)
        => (await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id)) is { } a ? ToDto(a) : null;

    public async Task<BankAccountDto> CreateBankAccountAsync(CreateBankAccountRequest request)
    {
        var account = new BankAccount
        {
            CompanyId = _tenant.CompanyId,
            AccountName = request.AccountName,
            AccountNumber = request.AccountNumber,
            BankName = request.BankName,
            AccountType = request.AccountType,
            Currency = request.Currency,
            CurrentBalance = request.OpeningBalance,
            AvailableBalance = request.OpeningBalance,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        _db.BankAccounts.Add(account);
        await _db.SaveChangesAsync();
        return ToDto(account);
    }

    public async Task<BankAccountDto> UpdateBankAccountAsync(string id, CreateBankAccountRequest request)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new KeyNotFoundException($"Bank account {id} not found");

        account.AccountName = request.AccountName;
        account.AccountNumber = request.AccountNumber;
        account.BankName = request.BankName;
        account.AccountType = request.AccountType;
        account.Currency = request.Currency;

        await _db.SaveChangesAsync();
        return ToDto(account);
    }

    public async Task DeleteBankAccountAsync(string id)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id);
        if (account is not null)
        {
            account.IsActive = false;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<BankTransactionDto>> GetTransactionsByAccountAsync(string accountId)
    {
        var accountName = (await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == accountId))?.AccountName;
        var transactions = await ScopedTransactions.Where(t => t.BankAccountId == accountId)
            .OrderByDescending(t => t.TransactionDate).ToListAsync();
        return transactions.Select(t => ToDto(t, accountName));
    }

    public async Task<BankTransactionDto?> GetTransactionByIdAsync(string id)
    {
        var t = await ScopedTransactions.FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return null;
        var accountName = (await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == t.BankAccountId))?.AccountName;
        return ToDto(t, accountName);
    }

    public async Task<BankTransactionDto> CreateTransactionAsync(CreateBankTransactionRequest request)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == request.BankAccountId)
            ?? throw new KeyNotFoundException($"Bank account {request.BankAccountId} not found");

        var lastTransaction = await ScopedTransactions
            .Where(t => t.BankAccountId == request.BankAccountId)
            .OrderByDescending(t => t.TransactionDate)
            .FirstOrDefaultAsync();

        var runningBalance = lastTransaction?.RunningBalance ?? account.CurrentBalance;
        runningBalance += request.Amount;

        var transaction = new BankTransaction
        {
            CompanyId = _tenant.CompanyId,
            BankAccountId = request.BankAccountId,
            TransactionDate = request.TransactionDate,
            Description = request.Description,
            Reference = request.Reference,
            Amount = request.Amount,
            Type = request.Type,
            RunningBalance = runningBalance,
            Category = request.Category,
            IsReconciled = false,
            CreatedDate = DateTime.UtcNow
        };

        _db.BankTransactions.Add(transaction);
        await _db.SaveChangesAsync();
        return ToDto(transaction, account.AccountName);
    }

    public async Task DeleteTransactionAsync(string id)
    {
        var transaction = await ScopedTransactions.FirstOrDefaultAsync(t => t.Id == id);
        if (transaction is not null)
        {
            _db.BankTransactions.Remove(transaction);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<BankTransactionDto> ReconcileTransactionAsync(ReconcileTransactionRequest request)
    {
        var transaction = await ScopedTransactions.FirstOrDefaultAsync(t => t.Id == request.TransactionId)
            ?? throw new KeyNotFoundException($"Transaction {request.TransactionId} not found");

        transaction.IsReconciled = true;
        transaction.MatchedToInvoiceId = request.MatchedToInvoiceId;
        transaction.MatchedToBillId = request.MatchedToBillId;
        transaction.MatchedToPaymentId = request.MatchedToPaymentId;

        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == transaction.BankAccountId);
        if (account is not null)
            account.LastReconciledDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDto(transaction, account?.AccountName);
    }

    public async Task<IEnumerable<BankTransactionDto>> GetUnreconciledTransactionsAsync(string accountId)
    {
        var accountName = (await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == accountId))?.AccountName;
        var transactions = await ScopedTransactions.Where(t => t.BankAccountId == accountId && !t.IsReconciled)
            .OrderByDescending(t => t.TransactionDate).ToListAsync();
        return transactions.Select(t => ToDto(t, accountName));
    }

    private static BankAccountDto ToDto(BankAccount a) => new()
    {
        Id = a.Id,
        AccountName = a.AccountName,
        AccountNumber = a.AccountNumber,
        BankName = a.BankName,
        AccountType = a.AccountType,
        Currency = a.Currency,
        CurrentBalance = a.CurrentBalance,
        AvailableBalance = a.AvailableBalance,
        IsActive = a.IsActive,
        CreatedDate = a.CreatedDate,
        LastReconciledDate = a.LastReconciledDate
    };

    private static BankTransactionDto ToDto(BankTransaction t, string? accountName = null) => new()
    {
        Id = t.Id,
        BankAccountId = t.BankAccountId,
        BankAccountName = accountName ?? string.Empty,
        TransactionDate = t.TransactionDate,
        Description = t.Description,
        Reference = t.Reference,
        Amount = t.Amount,
        Type = t.Type,
        RunningBalance = t.RunningBalance,
        Category = t.Category,
        IsReconciled = t.IsReconciled,
        MatchedToInvoiceId = t.MatchedToInvoiceId,
        MatchedToBillId = t.MatchedToBillId,
        MatchedToPaymentId = t.MatchedToPaymentId,
        CreatedDate = t.CreatedDate
    };
}
