using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed record CatalogNameItem(int Id, string Name);

public sealed class AuthorGenreService
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public AuthorGenreService(DbContextOptions<LibraryDbContext> options)
    {
        _options = options;
    }

    public async Task<List<CatalogNameItem>> GetAuthorsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Authors
            .AsNoTracking()
            .OrderBy(author => author.FullName)
            .Select(author => new CatalogNameItem(
                author.Id,
                author.FullName))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CatalogNameItem>> GetGenresAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        return await db.Genres
            .AsNoTracking()
            .OrderBy(genre => genre.Name)
            .Select(genre => new CatalogNameItem(
                genre.Id,
                genre.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAuthorAsync(
        int? id,
        string name,
        CancellationToken cancellationToken = default)
    {
        name = ValidateName(name, 200);

        await using var db = new LibraryDbContext(_options);

        var duplicate = await db.Authors.AnyAsync(
            author => author.FullName == name &&
                      (!id.HasValue || author.Id != id.Value),
            cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "Автор с таким именем уже существует.");
        }

        Author author;
        if (id.HasValue)
        {
            author = await db.Authors.SingleOrDefaultAsync(
                item => item.Id == id.Value,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "Автор не найден.");
        }
        else
        {
            author = new Author();
            db.Authors.Add(author);
        }

        author.FullName = name;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveGenreAsync(
        int? id,
        string name,
        CancellationToken cancellationToken = default)
    {
        name = ValidateName(name, 100);

        await using var db = new LibraryDbContext(_options);

        var duplicate = await db.Genres.AnyAsync(
            genre => genre.Name == name &&
                     (!id.HasValue || genre.Id != id.Value),
            cancellationToken);

        if (duplicate)
        {
            throw new InvalidOperationException(
                "Жанр с таким названием уже существует.");
        }

        Genre genre;
        if (id.HasValue)
        {
            genre = await db.Genres.SingleOrDefaultAsync(
                item => item.Id == id.Value,
                cancellationToken)
                ?? throw new InvalidOperationException(
                    "Жанр не найден.");
        }
        else
        {
            genre = new Genre();
            db.Genres.Add(genre);
        }

        genre.Name = name;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAuthorAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var author = await db.Authors.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken)
            ?? throw new InvalidOperationException("Автор не найден.");

        if (await db.Books.AnyAsync(
                book => book.AuthorId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить автора, пока к нему привязаны книги.");
        }

        db.Authors.Remove(author);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteGenreAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var db = new LibraryDbContext(_options);

        var genre = await db.Genres.SingleOrDefaultAsync(
            item => item.Id == id,
            cancellationToken)
            ?? throw new InvalidOperationException("Жанр не найден.");

        if (await db.Books.AnyAsync(
                book => book.GenreId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить жанр, пока к нему привязаны книги.");
        }

        db.Genres.Remove(genre);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string ValidateName(string name, int maximumLength)
    {
        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException(
                "Название не должно быть пустым.");
        }

        if (name.Length > maximumLength)
        {
            throw new InvalidOperationException(
                $"Максимальная длина названия — {maximumLength} символов.");
        }

        return name;
    }
}