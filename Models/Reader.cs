namespace LibraryManagementSystem.Models;

public class Reader
{
    public long Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string LibraryCardNumber { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsBlocked { get; set; }

    public string? BlockedReason { get; set; }

    public ICollection<Loan> Loans { get; set; } = new List<Loan>();

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}