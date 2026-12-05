using Microsoft.Extensions.Configuration;

namespace LibraryManagementSystem.Services;

public sealed record LibraryPolicy(
    int DefaultLoanDays,
    int MaxActiveLoans,
    int BlockingOverdueDays)
{
    public static LibraryPolicy FromConfiguration(
        IConfiguration configuration)
    {
        var policy = new LibraryPolicy(
            ReadInt(configuration, "Library:DefaultLoanDays"),
            ReadInt(configuration, "Library:MaxActiveLoans"),
            ReadInt(configuration, "Library:BlockingOverdueDays"));

        if (policy.DefaultLoanDays <= 0)
        {
            throw new InvalidOperationException(
                "Library:DefaultLoanDays должен быть больше нуля.");
        }

        if (policy.MaxActiveLoans <= 0)
        {
            throw new InvalidOperationException(
                "Library:MaxActiveLoans должен быть больше нуля.");
        }

        if (policy.BlockingOverdueDays < 0)
        {
            throw new InvalidOperationException(
                "Library:BlockingOverdueDays не может быть отрицательным.");
        }

        return policy;
    }

    private static int ReadInt(
        IConfiguration configuration,
        string key)
    {
        if (!int.TryParse(configuration[key], out var value))
        {
            throw new InvalidOperationException(
                $"Проверьте параметр {key} в appsettings.json.");
        }

        return value;
    }
}