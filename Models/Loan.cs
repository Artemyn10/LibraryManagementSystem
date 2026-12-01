namespace LibraryManagementSystem.Models;

public class Loan
{
    public long Id { get; set; }

    public long BookId { get; set; }

    public Book Book { get; set; } = null!;

    public long ReaderId { get; set; }

    public Reader Reader { get; set; } = null!;

    public DateTime IssueDate { get; set; }

    public DateTime DueDate { get; set; }

    public DateTime? ReturnDate { get; set; }

    public string Status { get; set; } = LoanStatuses.OnHand;
}

public static class LoanStatuses
{
    public const string OnHand = "На руках";
    public const string Returned = "Возвращена";
    public const string Overdue = "Просрочена";
}