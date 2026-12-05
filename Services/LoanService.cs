using System.Data;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record LoanBookChoice(long Id, string Caption);

public sealed record LoanReaderChoice(long Id, string Caption);

public sealed record LoanListItem(
    long Id,
    string BookTitle,
    string ISBN,
    string ReaderName,
    string LibraryCardNumber,
    DateTime IssueDate,
    DateTime DueDate,
    DateTime? ReturnDate,
    string Status,
    int OverdueDays);

public sealed class LoanService
{
    private const string GeneratedBlockReasonPrefix =
        "Есть невозвращённая книга";

    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly int _defaultLoanDays;
    private readonly int _maxActiveLoans;
    private readonly int _blockingOverdueDays;

    public LoanService(
        DbContextOptions<LibraryDbContext> options,
        int defaultLoanDays,
        int maxActiveLoans,
        int blockingOverdueDays)
    {
        if (defaultLoanDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultLoanDays));
        }

        if (maxActiveLoans <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxActiveLoans));
        }

        if (blockingOverdueDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockingOverdueDays));
        }

        _options = options;
        _defaultLoanDays = defaultLoanDays;
        _maxActiveLoans = maxActiveLoans;
        _blockingOverdueDays = blockingOverdueDays;
    }

    public DateTime GetDefaultDueDate() =>
        DateTime.Today.AddDays(_defaultLoanDays);

    public async Task<List<LoanBookChoice>> GetAvailableBooksAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Books
            .AsNoTracking()
            .Where(book => !book.IsArchived && book.AvailableCopies > 0)
            .OrderBy(book => book.Title)
            .Select(book => new LoanBookChoice(
                book.Id,
                $"{book.Title} — {book.Author.FullName} " +
                $"(доступно: {book.AvailableCopies})"))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<LoanReaderChoice>> GetEligibleReadersAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Readers
            .AsNoTracking()
            .Where(reader => !reader.IsBlocked)
            .OrderBy(reader => reader.FullName)
            .Select(reader => new LoanReaderChoice(
                reader.Id,
                $"{reader.FullName} — {reader.LibraryCardNumber}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<LoanListItem>> GetLoansAsync(
        string? searchText,
        string statusFilter,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var query = db.Loans.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{searchText.Trim()}%";

            query = query.Where(loan =>
                EF.Functions.ILike(loan.Book.Title, pattern) ||
                EF.Functions.ILike(loan.Book.ISBN, pattern) ||
                EF.Functions.ILike(loan.Reader.FullName, pattern) ||
                EF.Functions.ILike(
                    loan.Reader.LibraryCardNumber,
                    pattern));
        }

        var today = DateTime.Today;

        query = statusFilter switch
        {
            "Активные" => query.Where(loan =>
                loan.ReturnDate == null &&
                loan.Status != LoanStatuses.Returned),

            "Просроченные" => query.Where(loan =>
                loan.ReturnDate == null &&
                loan.Status != LoanStatuses.Returned &&
                loan.DueDate < today),

            "Возвращённые" => query.Where(loan =>
                loan.ReturnDate != null ||
                loan.Status == LoanStatuses.Returned),

            _ => query
        };

        var rows = await query
            .OrderByDescending(loan => loan.IssueDate)
            .Select(loan => new LoanRow(
                loan.Id,
                loan.Book.Title,
                loan.Book.ISBN,
                loan.Reader.FullName,
                loan.Reader.LibraryCardNumber,
                loan.IssueDate,
                loan.DueDate,
                loan.ReturnDate,
                loan.Status))
            .ToListAsync(cancellationToken);

        return rows.Select(row =>
        {
            var isReturned =
                row.ReturnDate.HasValue ||
                row.StoredStatus == LoanStatuses.Returned;

            var status = isReturned
                ? LoanStatuses.Returned
                : row.DueDate.Date < today
                    ? LoanStatuses.Overdue
                    : LoanStatuses.OnHand;

            var endDate = row.ReturnDate?.Date ?? today;

            var overdueDays = isReturned && !row.ReturnDate.HasValue
                ? 0
                : Math.Max(0, (endDate - row.DueDate.Date).Days);

            return new LoanListItem(
                row.Id,
                row.BookTitle,
                row.ISBN,
                row.ReaderName,
                row.LibraryCardNumber,
                row.IssueDate,
                row.DueDate,
                row.ReturnDate,
                status,
                overdueDays);
        }).ToList();
    }

    public async Task IssueAsync(
        long bookId,
        long readerId,
        DateTime dueDate,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        dueDate = dueDate.Date;

        if (dueDate <= today)
        {
            throw new InvalidOperationException(
                "Срок возврата должен быть позже даты выдачи.");
        }

        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var reader = await db.Readers.SingleOrDefaultAsync(
            item => item.Id == readerId,
            cancellationToken);

        if (reader is null)
        {
            throw new InvalidOperationException(
                "Выбранный читатель не найден.");
        }

        await RefreshReaderBlockAsync(db, reader, cancellationToken);

        if (reader.IsBlocked)
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            throw new InvalidOperationException(
                $"Выдача запрещена: читатель {reader.LibraryCardNumber} заблокирован. " +
                (reader.BlockedReason ?? string.Empty));
        }

        var activeLoansCount = await db.Loans.CountAsync(
            loan => loan.ReaderId == readerId &&
                    loan.ReturnDate == null &&
                    loan.Status != LoanStatuses.Returned,
            cancellationToken);

        if (activeLoansCount >= _maxActiveLoans)
        {
            throw new InvalidOperationException(
                $"Нельзя выдать книгу: читатель уже имеет " +
                $"{activeLoansCount} активных выдач. " +
                $"Допустимый максимум — {_maxActiveLoans}.");
        }

        var bookExists = await db.Books.AnyAsync(
            book => book.Id == bookId && !book.IsArchived,
            cancellationToken);

        if (!bookExists)
        {
            throw new InvalidOperationException(
                "Книга не найдена или находится в архиве.");
        }

        var updatedBooks = await db.Books
            .Where(book =>
                book.Id == bookId &&
                !book.IsArchived &&
                book.AvailableCopies > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    book => book.AvailableCopies,
                    book => book.AvailableCopies - 1),
                cancellationToken);

        if (updatedBooks == 0)
        {
            throw new InvalidOperationException(
                "Нет доступных экземпляров этой книги. Обновите список книг.");
        }

        db.Loans.Add(new Loan
        {
            BookId = bookId,
            ReaderId = readerId,
            IssueDate = today,
            DueDate = dueDate,
            ReturnDate = null,
            Status = dueDate < today
                ? LoanStatuses.Overdue
                : LoanStatuses.OnHand
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ReturnAsync(
        long loanId,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var loan = await db.Loans
            .Include(item => item.Reader)
            .SingleOrDefaultAsync(
                item => item.Id == loanId,
                cancellationToken);

        if (loan is null)
        {
            throw new InvalidOperationException("Выдача не найдена.");
        }

        if (loan.ReturnDate.HasValue ||
            loan.Status == LoanStatuses.Returned)
        {
            throw new InvalidOperationException(
                "Эта книга уже отмечена как возвращённая.");
        }

        var updatedBooks = await db.Books
            .Where(book =>
                book.Id == loan.BookId &&
                book.AvailableCopies < book.TotalCopies)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    book => book.AvailableCopies,
                    book => book.AvailableCopies + 1),
                cancellationToken);

        if (updatedBooks == 0)
        {
            throw new InvalidOperationException(
                "Не удалось увеличить остаток экземпляров. " +
                "Проверьте количество книги в каталоге.");
        }

        loan.ReturnDate = DateTime.Today;
        loan.Status = LoanStatuses.Returned;

        await RefreshReaderBlockAsync(
            db,
            loan.Reader,
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task RefreshReaderBlockAsync(
        LibraryDbContext db,
        Reader reader,
        CancellationToken cancellationToken)
    {
        var overdueCutoff = DateTime.Today
            .AddDays(-_blockingOverdueDays);

        var hasLongOverdueLoan = await db.Loans.AnyAsync(
            loan => loan.ReaderId == reader.Id &&
                    loan.ReturnDate == null &&
                    loan.Status != LoanStatuses.Returned &&
                    loan.DueDate < overdueCutoff,
            cancellationToken);

        if (hasLongOverdueLoan)
        {
            reader.IsBlocked = true;
            reader.BlockedReason =
                $"Есть невозвращённая книга с просрочкой более " +
                $"{_blockingOverdueDays} дней.";
            return;
        }

        if (reader.IsBlocked &&
            reader.BlockedReason?.StartsWith(
                GeneratedBlockReasonPrefix,
                StringComparison.Ordinal) == true)
        {
            reader.IsBlocked = false;
            reader.BlockedReason = null;
        }
    }

    private sealed record LoanRow(
        long Id,
        string BookTitle,
        string ISBN,
        string ReaderName,
        string LibraryCardNumber,
        DateTime IssueDate,
        DateTime DueDate,
        DateTime? ReturnDate,
        string StoredStatus);
}