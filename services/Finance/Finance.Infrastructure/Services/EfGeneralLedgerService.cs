using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

public class EfGeneralLedgerService : IGeneralLedgerService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;

    public EfGeneralLedgerService(FinanceDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private IQueryable<Account> ScopedAccounts => _db.Accounts.Where(a => a.CompanyId == _tenant.CompanyId);
    private IQueryable<JournalEntry> ScopedEntries => _db.JournalEntries.Include(e => e.Lines)
        .Where(e => e.CompanyId == _tenant.CompanyId);

    public async Task<IEnumerable<AccountDto>> GetAllAccountsAsync()
        => (await ScopedAccounts.ToListAsync()).Select(ToDto);

    public async Task<AccountDto?> GetAccountByIdAsync(int id)
        => (await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id)) is { } a ? ToDto(a) : null;

    public async Task<AccountDto> CreateAccountAsync(CreateAccountRequest request)
    {
        var account = new Account
        {
            CompanyId = _tenant.CompanyId,
            AccountNumber = request.AccountNumber,
            AccountName = request.AccountName,
            AccountType = request.AccountType,
            Description = request.Description,
            ParentAccountId = request.ParentAccountId,
            Balance = 0,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        return ToDto(account);
    }

    public async Task<AccountDto> UpdateAccountAsync(int id, UpdateAccountRequest request)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new InvalidOperationException("Account not found");

        account.AccountName = request.AccountName;
        account.Description = request.Description;
        account.IsActive = request.IsActive;

        await _db.SaveChangesAsync();
        return ToDto(account);
    }

    public async Task DeleteAccountAsync(int id)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new InvalidOperationException("Account not found");

        if (account.Balance != 0)
            throw new InvalidOperationException("Cannot delete account with non-zero balance");

        account.IsActive = false;
        await _db.SaveChangesAsync();
    }

    public async Task<IEnumerable<AccountDto>> GetAccountsByTypeAsync(AccountType type)
        => (await ScopedAccounts.Where(a => a.AccountType == type && a.IsActive).ToListAsync()).Select(ToDto);

    public async Task<IEnumerable<JournalEntryDto>> GetAllJournalEntriesAsync()
        => (await ScopedEntries.ToListAsync()).Select(ToDto);

    public async Task<JournalEntryDto?> GetJournalEntryByIdAsync(int id)
        => (await ScopedEntries.FirstOrDefaultAsync(e => e.Id == id)) is { } e ? ToDto(e) : null;

    public async Task<JournalEntryDto> CreateJournalEntryAsync(CreateJournalEntryRequest request)
    {
        var count = await ScopedEntries.CountAsync();
        var entry = new JournalEntry
        {
            CompanyId = _tenant.CompanyId,
            EntryNumber = $"JE-{count + 1:000}",
            EntryDate = request.EntryDate,
            Description = request.Description,
            Reference = request.Reference,
            Source = JournalEntrySource.Manual,
            Status = JournalEntryStatus.Draft,
            CreatedBy = "User",
            CreatedDate = DateTime.UtcNow
        };

        int lineNumber = 1;
        foreach (var lineRequest in request.Lines)
        {
            var account = await ScopedAccounts.FirstAsync(a => a.Id == lineRequest.AccountId);
            entry.Lines.Add(new JournalLine
            {
                LineNumber = lineNumber++,
                AccountId = lineRequest.AccountId,
                AccountNumber = account.AccountNumber,
                AccountName = account.AccountName,
                DebitAmount = lineRequest.DebitAmount,
                CreditAmount = lineRequest.CreditAmount,
                Description = lineRequest.Description
            });
        }

        if (entry.TotalDebits != entry.TotalCredits)
            throw new InvalidOperationException("Journal entry debits and credits must be equal");

        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync();
        return ToDto(entry);
    }

    public async Task PostJournalEntryAsync(int id)
    {
        var entry = await ScopedEntries.FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new InvalidOperationException("Journal entry not found");

        if (entry.Status != JournalEntryStatus.Draft)
            throw new InvalidOperationException("Only draft entries can be posted");

        if (entry.TotalDebits != entry.TotalCredits)
            throw new InvalidOperationException("Cannot post unbalanced entry");

        entry.Status = JournalEntryStatus.Posted;
        entry.PostedDate = DateTime.UtcNow;

        foreach (var line in entry.Lines)
        {
            var account = await ScopedAccounts.FirstAsync(a => a.Id == line.AccountId);

            if (account.AccountType == AccountType.Asset || account.AccountType == AccountType.Expense)
                account.Balance += line.DebitAmount - line.CreditAmount;
            else
                account.Balance += line.CreditAmount - line.DebitAmount;
        }

        await _db.SaveChangesAsync();
    }

    public async Task VoidJournalEntryAsync(int id)
    {
        var entry = await ScopedEntries.FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new InvalidOperationException("Journal entry not found");

        if (entry.Status == JournalEntryStatus.Void)
            throw new InvalidOperationException("Entry is already voided");

        if (entry.Status == JournalEntryStatus.Posted)
        {
            foreach (var line in entry.Lines)
            {
                var account = await ScopedAccounts.FirstAsync(a => a.Id == line.AccountId);

                if (account.AccountType == AccountType.Asset || account.AccountType == AccountType.Expense)
                    account.Balance -= line.DebitAmount - line.CreditAmount;
                else
                    account.Balance -= line.CreditAmount - line.DebitAmount;
            }
        }

        entry.Status = JournalEntryStatus.Void;
        await _db.SaveChangesAsync();
    }

    public async Task<TrialBalanceDto> GetTrialBalanceAsync(DateTime asOfDate)
    {
        var trialBalance = new TrialBalanceDto { AsOfDate = asOfDate, Lines = new List<TrialBalanceLineDto>() };

        var accounts = await ScopedAccounts.Where(a => a.IsActive).OrderBy(a => a.AccountNumber).ToListAsync();
        foreach (var account in accounts)
        {
            var line = new TrialBalanceLineDto
            {
                AccountId = account.Id,
                AccountNumber = account.AccountNumber,
                AccountName = account.AccountName,
                AccountType = account.AccountType
            };

            if (account.Balance >= 0)
            {
                if (account.AccountType == AccountType.Asset || account.AccountType == AccountType.Expense)
                    line.DebitBalance = account.Balance;
                else
                    line.CreditBalance = account.Balance;
            }
            else
            {
                if (account.AccountType == AccountType.Asset || account.AccountType == AccountType.Expense)
                    line.CreditBalance = Math.Abs(account.Balance);
                else
                    line.DebitBalance = Math.Abs(account.Balance);
            }

            trialBalance.Lines.Add(line);
        }

        trialBalance.TotalDebits = trialBalance.Lines.Sum(l => l.DebitBalance);
        trialBalance.TotalCredits = trialBalance.Lines.Sum(l => l.CreditBalance);

        return trialBalance;
    }

    public async Task<AccountHistoryDto> GetAccountHistoryAsync(int accountId, DateTime fromDate, DateTime toDate)
    {
        var account = await ScopedAccounts.FirstOrDefaultAsync(a => a.Id == accountId)
            ?? throw new InvalidOperationException("Account not found");

        var history = new AccountHistoryDto
        {
            AccountId = account.Id,
            AccountNumber = account.AccountNumber,
            AccountName = account.AccountName,
            FromDate = fromDate,
            ToDate = toDate,
            BeginningBalance = 0,
            Transactions = new List<AccountHistoryLineDto>()
        };

        var relevantEntries = (await ScopedEntries
            .Where(e => e.Status == JournalEntryStatus.Posted && e.EntryDate >= fromDate && e.EntryDate <= toDate)
            .ToListAsync())
            .Where(e => e.Lines.Any(l => l.AccountId == accountId))
            .OrderBy(e => e.EntryDate);

        decimal runningBalance = history.BeginningBalance;

        foreach (var entry in relevantEntries)
        {
            var line = entry.Lines.First(l => l.AccountId == accountId);

            decimal change = account.AccountType == AccountType.Asset || account.AccountType == AccountType.Expense
                ? line.DebitAmount - line.CreditAmount
                : line.CreditAmount - line.DebitAmount;

            runningBalance += change;

            history.Transactions.Add(new AccountHistoryLineDto
            {
                Date = entry.EntryDate,
                EntryNumber = entry.EntryNumber,
                Description = line.Description,
                DebitAmount = line.DebitAmount,
                CreditAmount = line.CreditAmount,
                RunningBalance = runningBalance
            });
        }

        history.EndingBalance = runningBalance;
        return history;
    }

    private static AccountDto ToDto(Account a) => new()
    {
        Id = a.Id,
        AccountNumber = a.AccountNumber,
        AccountName = a.AccountName,
        AccountType = a.AccountType,
        Description = a.Description,
        ParentAccountId = a.ParentAccountId,
        Balance = a.Balance,
        IsActive = a.IsActive,
        CreatedDate = a.CreatedDate
    };

    private static JournalEntryDto ToDto(JournalEntry e) => new()
    {
        Id = e.Id,
        EntryNumber = e.EntryNumber,
        EntryDate = e.EntryDate,
        Description = e.Description,
        Reference = e.Reference,
        Source = e.Source,
        Status = e.Status,
        Lines = e.Lines.Select(l => new JournalLineDto
        {
            Id = l.Id,
            LineNumber = l.LineNumber,
            AccountId = l.AccountId,
            AccountNumber = l.AccountNumber,
            AccountName = l.AccountName,
            DebitAmount = l.DebitAmount,
            CreditAmount = l.CreditAmount,
            Description = l.Description
        }).ToList(),
        TotalDebits = e.TotalDebits,
        TotalCredits = e.TotalCredits,
        CreatedBy = e.CreatedBy,
        CreatedDate = e.CreatedDate,
        PostedDate = e.PostedDate
    };
}
