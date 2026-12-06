using System.Data;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record ReservationChoice(long Id, string Caption);

public sealed record ReservationListItem(
    long Id,
    string BookTitle,
    string ISBN,
    string ReaderName,
    string LibraryCardNumber,
    DateTimeOffset ReservationDate,
    DateTimeOffset ExpirationDate,
    string Status,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt);

public sealed class ReservationService
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly int _reservationDays;
    private readonly int _defaultLoanDays;
    private readonly EmailNotificationService _emailService;

    public ReservationService(
    DbContextOptions<LibraryDbContext> options,
    int reservationDays,
    int defaultLoanDays,
    EmailNotificationService emailService)
    {
        if (reservationDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reservationDays));
        }

        if (defaultLoanDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultLoanDays));
        }

        _options = options;
        _reservationDays = reservationDays;
        _defaultLoanDays = defaultLoanDays;
        _emailService = emailService;
    }

    public async Task<List<ReservationChoice>> GetAvailableBooksAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Books
            .AsNoTracking()
            .Where(book =>
                !book.IsArchived &&
                book.AvailableCopies > 0)
            .OrderBy(book => book.Title)
            .Select(book => new ReservationChoice(
                book.Id,
                book.Title))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ReservationChoice>> GetActiveReadersAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Readers
            .AsNoTracking()
            .Where(reader => !reader.IsBlocked)
            .OrderBy(reader => reader.FullName)
            .Select(reader => new ReservationChoice(
                reader.Id,
                $"{reader.FullName} — {reader.LibraryCardNumber}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ReservationListItem>> GetReservationsAsync(
        string? searchText,
        string statusFilter,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var now = DateTimeOffset.UtcNow;

        await ExpireReservationsAsync(
            db,
            now,
            cancellationToken);

        var query = db.Reservations
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{searchText.Trim()}%";

            query = query.Where(reservation =>
                EF.Functions.ILike(reservation.Book.Title, pattern));
        }

        if (statusFilter != "Все")
        {
            query = query.Where(reservation =>
                reservation.Status == statusFilter);
        }

        return await query
            .OrderByDescending(reservation =>
                reservation.ReservationDate)
            .Select(reservation => new ReservationListItem(
                reservation.Id,
                reservation.Book.Title,
                reservation.Book.ISBN,
                reservation.Reader.FullName,
                reservation.Reader.LibraryCardNumber,
                reservation.ReservationDate,
                reservation.ExpirationDate,
                reservation.Status,
                reservation.CompletedAt,
                reservation.CancelledAt))
            .ToListAsync(cancellationToken);
    }

    public async Task CreateAsync(
        long bookId,
        long readerId,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var now = DateTimeOffset.UtcNow;

        await ExpireReservationsAsync(
            db,
            now,
            cancellationToken);

        var reader = await db.Readers
            .SingleOrDefaultAsync(
                item => item.Id == readerId,
                cancellationToken);

        if (reader is null)
        {
            throw new InvalidOperationException(
                "Читатель не найден.");
        }

        if (reader.IsBlocked)
        {
            throw new InvalidOperationException(
                "Заблокированный читатель не может создавать бронирование.");
        }

        var book = await db.Books
            .SingleOrDefaultAsync(
                item =>
                    item.Id == bookId &&
                    !item.IsArchived,
                cancellationToken);

        if (book is null)
        {
            throw new InvalidOperationException(
                "Книга не найдена или находится в архиве.");
        }

        var repeatedReservation = await db.Reservations.AnyAsync(
            reservation =>
                reservation.BookId == bookId &&
                reservation.ReaderId == readerId &&
                reservation.Status == ReservationStatuses.Active &&
                reservation.ExpirationDate > now,
            cancellationToken);

        if (repeatedReservation)
        {
            throw new InvalidOperationException(
                "У этого читателя уже есть активное бронирование данной книги.");
        }

        if (book.AvailableCopies <= 0)
        {
            throw new InvalidOperationException(
                "Книга недоступна для бронирования.");
        }

        var reservation = new Reservation
        {
            BookId = bookId,
            ReaderId = readerId,
            ReservationDate = now,
            ExpirationDate = now.AddDays(_reservationDays),
            Status = ReservationStatuses.Active
        };

        db.Reservations.Add(reservation);
        book.AvailableCopies--;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await _emailService.SendReservationReadyAsync(
            readerId,
            reservation.Id,
            reader.Email,
            reader.FullName,
            book.Title,
            cancellationToken);
    }

    public async Task CancelAsync(
        long reservationId,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var reservation = await db.Reservations
            .Include(item => item.Book)
            .SingleOrDefaultAsync(
                item => item.Id == reservationId,
                cancellationToken);

        if (reservation is null)
        {
            throw new InvalidOperationException(
                "Бронирование не найдено.");
        }

        if (reservation.Status != ReservationStatuses.Active)
        {
            throw new InvalidOperationException(
                "Можно отменить только активное бронирование.");
        }

        reservation.Status = ReservationStatuses.Cancelled;
        reservation.CancelledAt = DateTimeOffset.UtcNow;

        if (reservation.Book.AvailableCopies <
            reservation.Book.TotalCopies)
        {
            reservation.Book.AvailableCopies++;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task CompleteAsync(
    long reservationId,
    CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var reservation = await db.Reservations
            .Include(item => item.Reader)
            .SingleOrDefaultAsync(
                item => item.Id == reservationId,
                cancellationToken);

        if (reservation is null)
        {
            throw new InvalidOperationException("Бронирование не найдено.");
        }

        if (reservation.Status != ReservationStatuses.Active)
        {
            throw new InvalidOperationException(
                "Можно выполнить только активное бронирование.");
        }

        var now = DateTimeOffset.UtcNow;

        if (reservation.ExpirationDate <= now)
        {
            throw new InvalidOperationException("Срок бронирования истёк.");
        }

        if (reservation.Reader.IsBlocked)
        {
            throw new InvalidOperationException(
                "Выдача запрещена: читатель заблокирован.");
        }

        reservation.Status = ReservationStatuses.Completed;
        reservation.CompletedAt = now;

        db.Loans.Add(new Loan
        {
            BookId = reservation.BookId,
            ReaderId = reservation.ReaderId,
            IssueDate = DateTime.Today,
            DueDate = DateTime.Today.AddDays(_defaultLoanDays),
            ReturnDate = null,
            Status = LoanStatuses.OnHand
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task ExpireReservationsAsync(
        LibraryDbContext db,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var reservations = await db.Reservations
            .Include(reservation => reservation.Book)
            .Where(reservation =>
                reservation.Status == ReservationStatuses.Active &&
                reservation.ExpirationDate <= now)
            .ToListAsync(cancellationToken);

        foreach (var reservation in reservations)
        {
            reservation.Status = ReservationStatuses.Expired;

            if (reservation.Book.AvailableCopies <
                reservation.Book.TotalCopies)
            {
                reservation.Book.AvailableCopies++;
            }
        }

        if (reservations.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}