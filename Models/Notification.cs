namespace LibraryManagementSystem.Models;

public class Notification
{
    public long Id { get; set; }

    public long ReaderId { get; set; }

    public Reader Reader { get; set; } = null!;

    public long? ReservationId { get; set; }

    public Reservation? Reservation { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    public bool IsRead { get; set; }
}