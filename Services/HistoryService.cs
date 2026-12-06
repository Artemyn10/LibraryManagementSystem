using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record HistoryItem(
    DateTime OccurredAt,
    string Operation,
    string BookTitle,
    string ISBN,
    string ReaderName,
    string LibraryCardNumber,
    string Details);

public sealed class HistoryService
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public HistoryService(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
    }

    public async Task<List<HistoryItem>> GetHistoryAsync(
        string? searchText,
        string operationFilter,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var events = new List<HistoryItem>();
        var search = searchText?.Trim();
        var pattern = string.IsNullOrWhiteSpace(search)
            ? null
            : $"%{search}%";

        if (operationFilter is "Все" or "Выдачи" or "Возвраты")
        {
            var loansQuery = db.Loans.AsNoTracking();

            if (pattern is not null)
            {
                loansQuery = loansQuery.Where(loan =>
                    EF.Functions.ILike(loan.Book.Title, pattern) ||
                    EF.Functions.ILike(loan.Book.ISBN, pattern) ||
                    EF.Functions.ILike(loan.Reader.FullName, pattern) ||
                    EF.Functions.ILike(
                        loan.Reader.LibraryCardNumber,
                        pattern));
            }

            var loans = await loansQuery
                .Select(loan => new
                {
                    loan.IssueDate,
                    loan.DueDate,
                    loan.ReturnDate,
                    loan.Status,
                    BookTitle = loan.Book.Title,
                    loan.Book.ISBN,
                    ReaderName = loan.Reader.FullName,
                    loan.Reader.LibraryCardNumber
                })
                .ToListAsync(cancellationToken);

            foreach (var loan in loans)
            {
                if (operationFilter is "Все" or "Выдачи")
                {
                    events.Add(new HistoryItem(
                        loan.IssueDate.Date,
                        "Выдача",
                        loan.BookTitle,
                        loan.ISBN,
                        loan.ReaderName,
                        loan.LibraryCardNumber,
                        $"Срок возврата: {loan.DueDate:dd.MM.yyyy}. " +
                        $"Текущий статус: {GetLoanStatus(loan.Status, loan.DueDate, loan.ReturnDate)}."));
                }

                if (loan.ReturnDate.HasValue &&
                    operationFilter is "Все" or "Возвраты")
                {
                    var overdueDays = Math.Max(
                        0,
                        (loan.ReturnDate.Value.Date - loan.DueDate.Date).Days);

                    events.Add(new HistoryItem(
                        loan.ReturnDate.Value.Date,
                        "Возврат",
                        loan.BookTitle,
                        loan.ISBN,
                        loan.ReaderName,
                        loan.LibraryCardNumber,
                        $"Просрочка при возврате: {overdueDays} дн."));
                }
            }
        }

        if (operationFilter is "Все" or "Бронирования")
        {
            var reservationsQuery = db.Reservations.AsNoTracking();

            if (pattern is not null)
            {
                reservationsQuery = reservationsQuery.Where(reservation =>
                    EF.Functions.ILike(reservation.Book.Title, pattern) ||
                    EF.Functions.ILike(reservation.Book.ISBN, pattern) ||
                    EF.Functions.ILike(reservation.Reader.FullName, pattern) ||
                    EF.Functions.ILike(
                        reservation.Reader.LibraryCardNumber,
                        pattern));
            }

            var reservations = await reservationsQuery
                .Select(reservation => new
                {
                    reservation.ReservationDate,
                    reservation.ExpirationDate,
                    reservation.Status,
                    reservation.CompletedAt,
                    reservation.CancelledAt,
                    BookTitle = reservation.Book.Title,
                    reservation.Book.ISBN,
                    ReaderName = reservation.Reader.FullName,
                    reservation.Reader.LibraryCardNumber
                })
                .ToListAsync(cancellationToken);

            foreach (var reservation in reservations)
            {
                events.Add(new HistoryItem(
                    reservation.ReservationDate.LocalDateTime,
                    "Бронирование",
                    reservation.BookTitle,
                    reservation.ISBN,
                    reservation.ReaderName,
                    reservation.LibraryCardNumber,
                    $"Статус: {reservation.Status}. " +
                    $"Действовало до: {reservation.ExpirationDate.LocalDateTime:dd.MM.yyyy HH:mm}."));

                if (reservation.CompletedAt.HasValue)
                {
                    events.Add(new HistoryItem(
                        reservation.CompletedAt.Value.LocalDateTime,
                        "Бронирование выполнено",
                        reservation.BookTitle,
                        reservation.ISBN,
                        reservation.ReaderName,
                        reservation.LibraryCardNumber,
                        "По бронированию оформлена выдача."));
                }

                if (reservation.CancelledAt.HasValue)
                {
                    events.Add(new HistoryItem(
                        reservation.CancelledAt.Value.LocalDateTime,
                        "Бронирование отменено",
                        reservation.BookTitle,
                        reservation.ISBN,
                        reservation.ReaderName,
                        reservation.LibraryCardNumber,
                        "Бронирование отменено."));
                }

                if (reservation.Status == ReservationStatuses.Expired)
                {
                    events.Add(new HistoryItem(
                        reservation.ExpirationDate.LocalDateTime,
                        "Бронирование истекло",
                        reservation.BookTitle,
                        reservation.ISBN,
                        reservation.ReaderName,
                        reservation.LibraryCardNumber,
                        "Срок бронирования закончился."));
                }
            }
        }

        if (operationFilter is "Все" or "Уведомления")
        {
            var notificationsQuery = db.Notifications.AsNoTracking();

            if (pattern is not null)
            {
                notificationsQuery = notificationsQuery.Where(notification =>
                    EF.Functions.ILike(notification.Subject, pattern) ||
                    EF.Functions.ILike(notification.Reader.FullName, pattern) ||
                    EF.Functions.ILike(
                        notification.Reader.LibraryCardNumber,
                        pattern));
            }

            var notifications = await notificationsQuery
                .Select(notification => new
                {
                    notification.CreatedAt,
                    notification.Subject,
                    notification.SentAt,
                    ReaderName = notification.Reader.FullName,
                    notification.Reader.LibraryCardNumber
                })
                .ToListAsync(cancellationToken);

            foreach (var notification in notifications)
            {
                events.Add(new HistoryItem(
                    notification.CreatedAt.LocalDateTime,
                    "Уведомление",
                    string.Empty,
                    string.Empty,
                    notification.ReaderName,
                    notification.LibraryCardNumber,
                    $"{notification.Subject}. " +
                    (notification.SentAt.HasValue
                        ? $"Отправлено: {notification.SentAt.Value.LocalDateTime:dd.MM.yyyy HH:mm}."
                        : "Письмо не отмечено как отправленное.")));
            }
        }

        return events
            .OrderByDescending(item => item.OccurredAt)
            .ToList();
    }

    private static string GetLoanStatus(
        string storedStatus,
        DateTime dueDate,
        DateTime? returnDate)
    {
        if (returnDate.HasValue || storedStatus == LoanStatuses.Returned)
        {
            return LoanStatuses.Returned;
        }

        return dueDate.Date < DateTime.Today
            ? LoanStatuses.Overdue
            : LoanStatuses.OnHand;
    }
}