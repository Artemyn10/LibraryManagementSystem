namespace LibraryManagementSystem.Models;

public class Reservation
{
    public long Id { get; set; }

    public long BookId { get; set; }

    public Book Book { get; set; } = null!;

    public long ReaderId { get; set; }

    public Reader Reader { get; set; } = null!;

    public DateTimeOffset ReservationDate { get; set; }

    public DateTimeOffset ExpirationDate { get; set; }

    public string Status { get; set; } = ReservationStatuses.Active;

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public ICollection<Notification> Notifications { get; set; } =
        new List<Notification>();
}

public static class ReservationStatuses
{
    public const string Active = "Активно";
    public const string Completed = "Выполнено";
    public const string Cancelled = "Отменено";
    public const string Expired = "Истекло";
}