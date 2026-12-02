using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record BookLookupItem(int Id, string Name);

public sealed record BookListItem(
    long Id,
    string ISBN,
    string Title,
    int AuthorId,
    string AuthorName,
    int GenreId,
    string GenreName,
    int PublicationYear,
    int TotalCopies,
    int AvailableCopies,
    bool IsArchived)
{
    public string AvailabilityStatus =>
        IsArchived
            ? "В архиве"
            : AvailableCopies > 0
                ? "Доступна"
                : "Нет свободных экземпляров";
}

public sealed record BookEditModel(
    long? Id,
    string ISBN,
    string Title,
    int AuthorId,
    int GenreId,
    int PublicationYear,
    int TotalCopies);

public sealed class BookService
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public BookService(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
    }

    public async Task<List<BookListItem>> SearchAsync(
        string? searchText,
        int? authorId,
        int? genreId,
        bool availableOnly,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var query = db.Books
            .AsNoTracking()
            .Include(book => book.Author)
            .Include(book => book.Genre)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var pattern = $"%{searchText.Trim()}%";

            query = query.Where(book =>
                EF.Functions.ILike(book.Title, pattern) ||
                EF.Functions.ILike(book.ISBN, pattern) ||
                EF.Functions.ILike(book.Author.FullName, pattern) ||
                EF.Functions.ILike(book.Genre.Name, pattern));
        }

        if (authorId.HasValue)
        {
            query = query.Where(book => book.AuthorId == authorId.Value);
        }

        if (genreId.HasValue)
        {
            query = query.Where(book => book.GenreId == genreId.Value);
        }

        if (availableOnly)
        {
            query = query.Where(book =>
                !book.IsArchived && book.AvailableCopies > 0);
        }

        return await query
            .OrderBy(book => book.Title)
            .Select(book => new BookListItem(
                book.Id,
                book.ISBN,
                book.Title,
                book.AuthorId,
                book.Author.FullName,
                book.GenreId,
                book.Genre.Name,
                book.PublicationYear,
                book.TotalCopies,
                book.AvailableCopies,
                book.IsArchived))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<BookLookupItem>> GetAuthorsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Authors
            .AsNoTracking()
            .OrderBy(author => author.FullName)
            .Select(author => new BookLookupItem(author.Id, author.FullName))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<BookLookupItem>> GetGenresAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Genres
            .AsNoTracking()
            .OrderBy(genre => genre.Name)
            .Select(genre => new BookLookupItem(genre.Id, genre.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(
        BookEditModel model,
        CancellationToken cancellationToken = default)
    {
        var isbn = model.ISBN.Trim();
        var title = model.Title.Trim();

        if (string.IsNullOrWhiteSpace(isbn))
        {
            throw new InvalidOperationException("Введите ISBN.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException("Введите название книги.");
        }

        if (model.AuthorId <= 0)
        {
            throw new InvalidOperationException("Выберите автора.");
        }

        if (model.GenreId <= 0)
        {
            throw new InvalidOperationException("Выберите жанр.");
        }

        if (model.PublicationYear < 1000 ||
            model.PublicationYear > DateTime.Today.Year + 1)
        {
            throw new InvalidOperationException("Проверьте год издания.");
        }

        if (model.TotalCopies <= 0)
        {
            throw new InvalidOperationException(
                "Количество экземпляров должно быть положительным.");
        }

        await using var db = new LibraryDbContext(_options);

        if (!await db.Authors.AnyAsync(
                author => author.Id == model.AuthorId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Выбранный автор не найден.");
        }

        if (!await db.Genres.AnyAsync(
                genre => genre.Id == model.GenreId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Выбранный жанр не найден.");
        }

        var duplicateIsbn = await db.Books.AnyAsync(
            book => book.ISBN == isbn &&
                    (!model.Id.HasValue || book.Id != model.Id.Value),
            cancellationToken);

        if (duplicateIsbn)
        {
            throw new InvalidOperationException(
                "Книга с таким ISBN уже существует.");
        }

        if (!model.Id.HasValue)
        {
            db.Books.Add(new Book
            {
                ISBN = isbn,
                Title = title,
                AuthorId = model.AuthorId,
                GenreId = model.GenreId,
                PublicationYear = model.PublicationYear,
                TotalCopies = model.TotalCopies,
                AvailableCopies = model.TotalCopies,
                IsArchived = false
            });
        }
        else
        {
            var book = await db.Books.SingleOrDefaultAsync(
                item => item.Id == model.Id.Value,
                cancellationToken);

            if (book is null)
            {
                throw new InvalidOperationException(
                    "Редактируемая книга не найдена.");
            }

            var issuedCopies = book.TotalCopies - book.AvailableCopies;

            if (model.TotalCopies < issuedCopies)
            {
                throw new InvalidOperationException(
                    $"Нельзя установить экземпляров меньше, чем выдано сейчас ({issuedCopies}).");
            }

            book.ISBN = isbn;
            book.Title = title;
            book.AuthorId = model.AuthorId;
            book.GenreId = model.GenreId;
            book.PublicationYear = model.PublicationYear;
            book.TotalCopies = model.TotalCopies;
            book.AvailableCopies = model.TotalCopies - issuedCopies;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> DeleteOrArchiveAsync(
        long bookId,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var book = await db.Books.SingleOrDefaultAsync(
            item => item.Id == bookId,
            cancellationToken);

        if (book is null)
        {
            throw new InvalidOperationException("Книга не найдена.");
        }

        var hasActiveLoans = await db.Loans.AnyAsync(
            loan => loan.BookId == bookId &&
                    loan.Status != LoanStatuses.Returned,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;

        var hasActiveReservations = await db.Reservations.AnyAsync(
            reservation => reservation.BookId == bookId &&
                           reservation.Status == ReservationStatuses.Active &&
                           reservation.ExpirationDate > now,
            cancellationToken);

        if (hasActiveLoans || hasActiveReservations)
        {
            throw new InvalidOperationException(
                "Нельзя удалить или архивировать книгу с активными выдачами или бронированиями.");
        }

        var hasHistory =
            await db.Loans.AnyAsync(
                loan => loan.BookId == bookId,
                cancellationToken) ||
            await db.Reservations.AnyAsync(
                reservation => reservation.BookId == bookId,
                cancellationToken);

        if (hasHistory)
        {
            book.IsArchived = true;
            await db.SaveChangesAsync(cancellationToken);
            return "Книга архивирована. История выдач и бронирований сохранена.";
        }

        db.Books.Remove(book);
        await db.SaveChangesAsync(cancellationToken);
        return "Книга удалена.";
    }
}