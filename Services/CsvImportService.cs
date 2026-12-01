using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services;

public sealed class CsvImportService
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly int _blockingOverdueDays;

    public CsvImportService(
        DbContextOptions<LibraryDbContext> options,
        int blockingOverdueDays)
    {
        if (blockingOverdueDays < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(blockingOverdueDays));
        }

        _options = options;
        _blockingOverdueDays = blockingOverdueDays;
    }

    public async Task<CsvImportResult> ImportAllAsync(
        string booksPath,
        string readersPath,
        string loansPath,
        CancellationToken cancellationToken = default)
    {
        var bookRows = ReadRows(
            booksPath,
            "ISBN",
            "название",
            "автор",
            "год_издания",
            "жанр",
            "количество_экземпляров");

        var readerRows = ReadRows(
            readersPath,
            "ФИО",
            "номер_билета",
            "телефон",
            "email");

        var loanRows = ReadRows(
            loansPath,
            "ID_книги",
            "ID_читателя",
            "дата_выдачи",
            "срок_возврата",
            "статус");

        var errors = new List<string>();
        var booksImported = 0;
        var readersImported = 0;
        var loansImported = 0;

        await using var db = new LibraryDbContext(_options);
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var authors = (await db.Authors.ToListAsync(cancellationToken))
            .ToDictionary(x => x.FullName, StringComparer.OrdinalIgnoreCase);

        var genres = (await db.Genres.ToListAsync(cancellationToken))
            .ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

        var books = (await db.Books.ToListAsync(cancellationToken))
            .ToDictionary(x => NormalizeKey(x.ISBN), StringComparer.OrdinalIgnoreCase);

        foreach (var row in bookRows)
        {
            var isbn = row["isbn"];
            var title = row["название"];
            var authorName = row["автор"];
            var genreName = row["жанр"];

            if (string.IsNullOrWhiteSpace(isbn) ||
                string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(authorName) ||
                string.IsNullOrWhiteSpace(genreName))
            {
                errors.Add($"Книги.csv, строка {row.Number}: заполните ISBN, название, автора и жанр.");
                continue;
            }

            if (!int.TryParse(
                    row["год_издания"],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var publicationYear) ||
                publicationYear < 1000 ||
                publicationYear > DateTime.Today.Year + 1)
            {
                errors.Add($"Книги.csv, строка {row.Number}: некорректный год издания.");
                continue;
            }

            if (!int.TryParse(
                    row["количество_экземпляров"],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var totalCopies) ||
                totalCopies <= 0)
            {
                errors.Add($"Книги.csv, строка {row.Number}: количество экземпляров должно быть положительным числом.");
                continue;
            }

            var normalizedIsbn = NormalizeKey(isbn);

            if (books.ContainsKey(normalizedIsbn))
            {
                errors.Add($"Книги.csv, строка {row.Number}: ISBN {isbn} уже существует; строка пропущена.");
                continue;
            }

            if (!authors.TryGetValue(authorName, out var author))
            {
                author = new Author { FullName = authorName };
                authors.Add(authorName, author);
                db.Authors.Add(author);
            }

            if (!genres.TryGetValue(genreName, out var genre))
            {
                genre = new Genre { Name = genreName };
                genres.Add(genreName, genre);
                db.Genres.Add(genre);
            }

            var book = new Book
            {
                ISBN = isbn,
                Title = title,
                Author = author,
                Genre = genre,
                PublicationYear = publicationYear,
                TotalCopies = totalCopies,
                AvailableCopies = totalCopies,
                IsArchived = false
            };

            db.Books.Add(book);
            books.Add(normalizedIsbn, book);
            booksImported++;
        }

        var readers = (await db.Readers.ToListAsync(cancellationToken))
            .ToDictionary(
                x => NormalizeKey(x.LibraryCardNumber),
                StringComparer.OrdinalIgnoreCase);

        foreach (var row in readerRows)
        {
            var fullName = row["фио"];
            var cardNumber = row["номер_билета"];
            var phone = row["телефон"];
            var email = row["email"];

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(cardNumber) ||
                string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(email))
            {
                errors.Add($"Читатели.csv, строка {row.Number}: все поля обязательны.");
                continue;
            }

            if (!Regex.IsMatch(phone, @"^\+[1-9]\d{7,14}$"))
            {
                errors.Add($"Читатели.csv, строка {row.Number}: телефон должен быть в международном формате, например +79161234567.");
                continue;
            }

            if (!MailAddress.TryCreate(email, out _))
            {
                errors.Add($"Читатели.csv, строка {row.Number}: некорректный email.");
                continue;
            }

            var normalizedCardNumber = NormalizeKey(cardNumber);

            if (readers.ContainsKey(normalizedCardNumber))
            {
                errors.Add($"Читатели.csv, строка {row.Number}: номер билета {cardNumber} уже существует; строка пропущена.");
                continue;
            }

            var reader = new Reader
            {
                FullName = fullName,
                LibraryCardNumber = cardNumber,
                Phone = phone,
                Email = email,
                IsBlocked = false
            };

            db.Readers.Add(reader);
            readers.Add(normalizedCardNumber, reader);
            readersImported++;
        }

        await db.SaveChangesAsync(cancellationToken);

        // Перечитываем книги и читателей, чтобы у новых записей уже были Id.
        books = (await db.Books.ToListAsync(cancellationToken))
            .ToDictionary(x => NormalizeKey(x.ISBN), StringComparer.OrdinalIgnoreCase);

        readers = (await db.Readers.ToListAsync(cancellationToken))
            .ToDictionary(
                x => NormalizeKey(x.LibraryCardNumber),
                StringComparer.OrdinalIgnoreCase);

        var existingLoans = await db.Loans.ToListAsync(cancellationToken);
        var loanKeys = existingLoans
            .Select(CreateLoanKey)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var row in loanRows)
        {
            var isbn = NormalizeKey(row["id_книги"]);
            var cardNumber = NormalizeKey(row["id_читателя"]);

            if (!books.TryGetValue(isbn, out var book))
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: книга с ISBN {row["id_книги"]} не найдена.");
                continue;
            }

            if (!readers.TryGetValue(cardNumber, out var reader))
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: читатель с билетом {row["id_читателя"]} не найден.");
                continue;
            }

            if (!DateTime.TryParseExact(
                    row["дата_выдачи"],
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var issueDate) ||
                !DateTime.TryParseExact(
                    row["срок_возврата"],
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var dueDate) ||
                dueDate < issueDate)
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: проверьте даты в формате YYYY-MM-DD.");
                continue;
            }

            var inputStatus = row["статус"].Trim().ToLowerInvariant();
            var isReturned = inputStatus == "возвращена";
            var isOnHand = inputStatus == "на руках";

            if (!isReturned && !isOnHand)
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: неизвестный статус «{row["статус"]}».");
                continue;
            }

            var key = CreateLoanKey(book.Id, reader.Id, issueDate, dueDate);

            if (!loanKeys.Add(key))
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: такая выдача уже импортирована; строка пропущена.");
                continue;
            }

            if (!isReturned && book.AvailableCopies <= 0)
            {
                errors.Add($"Выдачи.csv, строка {row.Number}: у книги {book.Title} нет доступных экземпляров.");
                continue;
            }

            var status = isReturned
                ? LoanStatuses.Returned
                : dueDate.Date < DateTime.Today
                    ? LoanStatuses.Overdue
                    : LoanStatuses.OnHand;

            db.Loans.Add(new Loan
            {
                BookId = book.Id,
                ReaderId = reader.Id,
                IssueDate = issueDate.Date,
                DueDate = dueDate.Date,
                ReturnDate = null,
                Status = status
            });

            if (!isReturned)
            {
                book.AvailableCopies--;
            }

            loansImported++;
        }

        await db.SaveChangesAsync(cancellationToken);

        var overdueCutoff = DateTime.Today.AddDays(-_blockingOverdueDays);

        var blockedReaderIds = (await db.Loans
                .Where(x =>
                    x.Status != LoanStatuses.Returned &&
                    x.DueDate < overdueCutoff)
                .Select(x => x.ReaderId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var allReaders = await db.Readers.ToListAsync(cancellationToken);

        foreach (var reader in allReaders)
        {
            if (blockedReaderIds.Contains(reader.Id))
            {
                reader.IsBlocked = true;
                reader.BlockedReason =
                    $"Есть невозвращённая книга с просрочкой более {_blockingOverdueDays} дней.";
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CsvImportResult(
            booksImported,
            readersImported,
            loansImported,
            errors);
    }

    private static List<CsvRow> ReadRows(
        string path,
        params string[] requiredHeaders)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"CSV-файл не найден: {path}",
                path);
        }

        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            IgnoreBlankLines = true,
            TrimOptions = TrimOptions.Trim,
            PrepareHeaderForMatch = args =>
                args.Header.Trim().ToLowerInvariant()
        };

        using var reader = new StreamReader(
            path,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: true);

        using var csv = new CsvReader(reader, configuration);

        if (!csv.Read())
        {
            throw new InvalidDataException($"Файл пуст: {path}");
        }

        csv.ReadHeader();

        var headers = (csv.HeaderRecord ?? Array.Empty<string>())
            .Select(x => x.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missingHeaders = requiredHeaders
            .Where(x => !headers.Contains(x.ToLowerInvariant()))
            .ToArray();

        if (missingHeaders.Length > 0)
        {
            throw new InvalidDataException(
                $"В файле {Path.GetFileName(path)} отсутствуют заголовки: " +
                string.Join(", ", missingHeaders));
        }

        var rows = new List<CsvRow>();

        while (csv.Read())
        {
            var values = requiredHeaders.ToDictionary(
                header => header.ToLowerInvariant(),
                header => csv.GetField(header)?.Trim() ?? "",
                StringComparer.OrdinalIgnoreCase);

            rows.Add(new CsvRow(csv.Parser.Row, values));
        }

        return rows;
    }

    private static string NormalizeKey(string value) =>
        value.Trim().ToUpperInvariant();

    private static string CreateLoanKey(Loan loan) =>
        CreateLoanKey(loan.BookId, loan.ReaderId, loan.IssueDate, loan.DueDate);

    private static string CreateLoanKey(
        long bookId,
        long readerId,
        DateTime issueDate,
        DateTime dueDate) =>
        $"{bookId}|{readerId}|{issueDate:yyyyMMdd}|{dueDate:yyyyMMdd}";

    private sealed record CsvRow(
        int Number,
        Dictionary<string, string> Values)
    {
        public string this[string header] => Values[header];
    }
}