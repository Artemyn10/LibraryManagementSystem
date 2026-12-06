using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record DebtListItem(
    long LoanId,
    string ReaderName,
    string LibraryCardNumber,
    string BookTitle,
    string ISBN,
    DateTime IssueDate,
    DateTime DueDate,
    int OverdueDays,
    decimal Fine,
    string ReaderStatus);

public sealed class DebtService
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly FineCalculationService _fineService;

    public DebtService(
        DbContextOptions<LibraryDbContext> options,
        int finePerOverdueDay)
    {
        _options = options;
        _fineService = new FineCalculationService(
            finePerOverdueDay);
    }

    public async Task<List<DebtListItem>> GetDebtsAsync(
        string? readerName,
        string statusFilter,
        bool sortByFineDescending,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var query = db.Loans
            .AsNoTracking()
            .Where(loan =>
                loan.ReturnDate == null &&
                loan.Status != LoanStatuses.Returned &&
                loan.DueDate < DateTime.Today);

        if (!string.IsNullOrWhiteSpace(readerName))
        {
            var pattern = $"%{readerName.Trim()}%";

            query = query.Where(loan =>
                EF.Functions.ILike(loan.Reader.FullName, pattern));
        }

        if (statusFilter == "Заблокированные")
        {
            query = query.Where(loan => loan.Reader.IsBlocked);
        }
        else if (statusFilter == "Активные")
        {
            query = query.Where(loan => !loan.Reader.IsBlocked);
        }

        var loans = await query
            .Select(loan => new
            {
                loan.Id,
                loan.IssueDate,
                loan.DueDate,
                ReaderName = loan.Reader.FullName,
                LibraryCardNumber = loan.Reader.LibraryCardNumber,
                loan.Reader.IsBlocked,
                BookTitle = loan.Book.Title,
                loan.Book.ISBN
            })
            .ToListAsync(cancellationToken);

        var debts = loans.Select(loan =>
        {
            var overdueDays = _fineService.CalculateOverdueDays(
                loan.DueDate,
                null,
                DateTime.Today);

            var fine = _fineService.CalculateFine(
                loan.DueDate,
                null,
                DateTime.Today);

            return new DebtListItem(
                loan.Id,
                loan.ReaderName,
                loan.LibraryCardNumber,
                loan.BookTitle,
                loan.ISBN,
                loan.IssueDate,
                loan.DueDate,
                overdueDays,
                fine,
                loan.IsBlocked
                    ? "Заблокирован"
                    : "Активен");
        }).ToList();

        return sortByFineDescending
            ? debts
                .OrderByDescending(item => item.Fine)
                .ThenByDescending(item => item.OverdueDays)
                .ToList()
            : debts
                .OrderByDescending(item => item.OverdueDays)
                .ThenBy(item => item.ReaderName)
                .ToList();
    }
}