using LibraryManagementSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record DashboardStatistics(
    int TotalBooks,
    int AvailableCopies,
    int IssuedCopies,
    int TotalReaders,
    int OverdueLoans,
    int BlockedReaders,
    int ActiveReservations);

public sealed class DashboardService
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public DashboardService(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
    }

    public async Task<DashboardStatistics> GetStatisticsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var books = db.Books.Where(book => !book.IsArchived);

        var totalBooks = await books.CountAsync(cancellationToken);

        var totalCopies =
            await books.SumAsync(
                book => (int?)book.TotalCopies,
                cancellationToken) ?? 0;

        var availableCopies =
            await books.SumAsync(
                book => (int?)book.AvailableCopies,
                cancellationToken) ?? 0;

        var today = DateTime.Today;

        var overdueLoans = await db.Loans.CountAsync(
            loan => loan.Status != "Возвращена" &&
                    loan.DueDate < today,
            cancellationToken);

        var activeReservations = await db.Reservations.CountAsync(
            reservation => reservation.Status == "Активно" &&
                           reservation.ExpirationDate > DateTimeOffset.UtcNow,
            cancellationToken);

        var totalReaders = await db.Readers.CountAsync(cancellationToken);
        var blockedReaders = await db.Readers.CountAsync(
            reader => reader.IsBlocked,
            cancellationToken);

        return new DashboardStatistics(
            TotalBooks: totalBooks,
            AvailableCopies: availableCopies,
            IssuedCopies: totalCopies - availableCopies,
            TotalReaders: totalReaders,
            OverdueLoans: overdueLoans,
            BlockedReaders: blockedReaders,
            ActiveReservations: activeReservations);
    }
}