namespace LibraryManagementSystem.Services;

public sealed record CsvImportResult(
    int BooksImported,
    int ReadersImported,
    int LoansImported,
    IReadOnlyList<string> Errors);