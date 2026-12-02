using System.Net.Mail;
using System.Text.RegularExpressions;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record ReaderListItem(
    long Id,
    string FullName,
    string LibraryCardNumber,
    string Phone,
    string Email,
    bool IsBlocked,
    string? BlockedReason,
    int ActiveLoansCount)
{
    public string BlockedStatus =>
        IsBlocked ? "Заблокирован" : "Активен";
}

public sealed record ReaderLoanHistoryItem(
    string BookTitle,
    DateTime IssueDate,
    DateTime DueDate,
    DateTime? ReturnDate,
    string Status,
    int OverdueDays);

public sealed record ReaderDetails(
    ReaderListItem Reader,
    List<ReaderLoanHistoryItem> Loans);

public sealed record ReaderEditModel(
    long? Id,
    string FullName,
    string LibraryCardNumber,
    string Phone,
    string Email);

public sealed class ReaderService
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public ReaderService(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
    }

    public async Task<List<ReaderListItem>> SearchAsync(
        string? searchText,
        bool? isBlocked,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var query = db.Readers
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{searchText.Trim()}%";

            query = query.Where(reader =>
                EF.Functions.ILike(reader.FullName, pattern) ||
                EF.Functions.ILike(reader.LibraryCardNumber, pattern));
        }

        if (isBlocked.HasValue)
        {
            query = query.Where(reader =>
                reader.IsBlocked == isBlocked.Value);
        }

        return await query
            .OrderBy(reader => reader.FullName)
            .Select(reader => new ReaderListItem(
                reader.Id,
                reader.FullName,
                reader.LibraryCardNumber,
                reader.Phone,
                reader.Email,
                reader.IsBlocked,
                reader.BlockedReason,
                reader.Loans.Count(loan =>
                    loan.Status != LoanStatuses.Returned)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReaderDetails?> GetDetailsAsync(
        long readerId,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var reader = await db.Readers
            .AsNoTracking()
            .Where(item => item.Id == readerId)
            .Select(item => new ReaderListItem(
                item.Id,
                item.FullName,
                item.LibraryCardNumber,
                item.Phone,
                item.Email,
                item.IsBlocked,
                item.BlockedReason,
                item.Loans.Count(loan =>
                    loan.Status != LoanStatuses.Returned)))
            .SingleOrDefaultAsync(cancellationToken);

        if (reader is null)
        {
            return null;
        }

        var rawLoans = await db.Loans
            .AsNoTracking()
            .Where(loan => loan.ReaderId == readerId)
            .OrderByDescending(loan => loan.IssueDate)
            .Select(loan => new LoanRow(
                loan.Book.Title,
                loan.IssueDate,
                loan.DueDate,
                loan.ReturnDate,
                loan.Status))
            .ToListAsync(cancellationToken);

        var today = DateTime.Today;

        var history = rawLoans.Select(loan =>
        {
            var isReturned =
                loan.ReturnDate.HasValue ||
                loan.Status == LoanStatuses.Returned;

            var endDate = loan.ReturnDate?.Date ?? today;

            var overdueDays = isReturned && !loan.ReturnDate.HasValue
                ? 0
                : Math.Max(0, (endDate - loan.DueDate.Date).Days);

            var status = isReturned
                ? LoanStatuses.Returned
                : loan.DueDate.Date < today
                    ? LoanStatuses.Overdue
                    : LoanStatuses.OnHand;

            return new ReaderLoanHistoryItem(
                loan.BookTitle,
                loan.IssueDate,
                loan.DueDate,
                loan.ReturnDate,
                status,
                overdueDays);
        }).ToList();

        return new ReaderDetails(reader, history);
    }

    public async Task SaveAsync(
        ReaderEditModel model,
        CancellationToken cancellationToken = default)
    {
        var fullName = model.FullName.Trim();
        var cardNumber = model.LibraryCardNumber.Trim().ToUpperInvariant();
        var phone = model.Phone.Trim();
        var email = model.Email.Trim();

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new InvalidOperationException("Введите ФИО читателя.");
        }

        if (string.IsNullOrWhiteSpace(cardNumber))
        {
            throw new InvalidOperationException(
                "Введите номер читательского билета.");
        }

        if (!Regex.IsMatch(cardNumber, @"^[A-Z0-9-]{1,30}$"))
        {
            throw new InvalidOperationException(
                "Номер билета может содержать латинские буквы, цифры и дефис.");
        }

        if (!Regex.IsMatch(phone, @"^\+[1-9]\d{7,14}$"))
        {
            throw new InvalidOperationException(
                "Телефон укажите в международном формате, например +79161234567.");
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            throw new InvalidOperationException(
                "Введите корректный адрес электронной почты.");
        }

        await using var db = new LibraryDbContext(_options);

        var duplicateCard = await db.Readers.AnyAsync(
            reader =>
                reader.LibraryCardNumber == cardNumber &&
                (!model.Id.HasValue || reader.Id != model.Id.Value),
            cancellationToken);

        if (duplicateCard)
        {
            throw new InvalidOperationException(
                "Читательский билет с таким номером уже существует.");
        }

        Reader reader;

        if (model.Id.HasValue)
        {
            reader = await db.Readers.SingleOrDefaultAsync(
                item => item.Id == model.Id.Value,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "Редактируемый читатель не найден.");
        }
        else
        {
            reader = new Reader
            {
                IsBlocked = false
            };

            db.Readers.Add(reader);
        }

        reader.FullName = fullName;
        reader.LibraryCardNumber = cardNumber;
        reader.Phone = phone;
        reader.Email = email;

        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed record LoanRow(
        string BookTitle,
        DateTime IssueDate,
        DateTime DueDate,
        DateTime? ReturnDate,
        string Status);
}