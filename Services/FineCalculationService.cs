namespace LibraryManagementSystem.Services;

public sealed class FineCalculationService
{
    private readonly int _finePerOverdueDay;

    public FineCalculationService(int finePerOverdueDay)
    {
        if (finePerOverdueDay < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(finePerOverdueDay));
        }

        _finePerOverdueDay = finePerOverdueDay;
    }

    public int CalculateOverdueDays(
        DateTime dueDate,
        DateTime? returnDate,
        DateTime? calculationDate = null)
    {
        var endDate = (returnDate ?? calculationDate ?? DateTime.Today).Date;
        var overdueDays = (endDate - dueDate.Date).Days;

        return Math.Max(0, overdueDays);
    }

    public decimal CalculateFine(
        DateTime dueDate,
        DateTime? returnDate,
        DateTime? calculationDate = null)
    {
        var overdueDays = CalculateOverdueDays(
            dueDate,
            returnDate,
            calculationDate);

        return overdueDays * _finePerOverdueDay;
    }
}