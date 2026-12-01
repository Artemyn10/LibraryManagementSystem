using LibraryManagementSystem.Data;
using LibraryManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LibraryManagementSystem;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length > 0 &&
            string.Equals(args[0], "--import-csv", StringComparison.OrdinalIgnoreCase))
        {
            RunCsvImport();
            return;
        }

        Application.Run(new Form1());
    }

    private static void RunCsvImport()
    {
        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            var connectionString =
                configuration.GetConnectionString("LibraryDatabase");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Не задана строка подключения LibraryDatabase.");
            }

            if (!int.TryParse(
                    configuration["Library:BlockingOverdueDays"],
                    out var blockingOverdueDays))
            {
                throw new InvalidOperationException(
                    "Не задан параметр Library:BlockingOverdueDays в appsettings.json.");
            }

            var options = new DbContextOptionsBuilder<LibraryDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            var importFolder = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "Import");

            var service = new CsvImportService(
                options,
                blockingOverdueDays);

            var result = service.ImportAllAsync(
                    Path.Combine(importFolder, "Книги.csv"),
                    Path.Combine(importFolder, "Читатели.csv"),
                    Path.Combine(importFolder, "Выдачи.csv"))
                .GetAwaiter()
                .GetResult();

            var message =
                $"Импорт завершён.\n\n" +
                $"Книг: {result.BooksImported}\n" +
                $"Читателей: {result.ReadersImported}\n" +
                $"Выдач: {result.LoansImported}";

            if (result.Errors.Count > 0)
            {
                message += "\n\nПропущенные строки и ошибки:\n" +
                           string.Join("\n", result.Errors);
            }

            MessageBox.Show(
                message,
                "Импорт CSV",
                MessageBoxButtons.OK,
                result.Errors.Count == 0
                    ? MessageBoxIcon.Information
                    : MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                exception.ToString(),
                "Ошибка импорта",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}