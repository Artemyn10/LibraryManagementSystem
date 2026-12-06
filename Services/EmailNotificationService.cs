using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Mail;

namespace LibraryManagementSystem.Services;

public sealed class EmailNotificationService
{
    private readonly DbContextOptions<LibraryDbContext> _options;
    private readonly string? _host;
    private readonly int _port;
    private readonly string? _username;
    private readonly string? _password;
    private readonly string? _from;

    public EmailNotificationService(
        DbContextOptions<LibraryDbContext> options,
        string? host,
        int port,
        string? username,
        string? password,
        string? from)
    {
        _options = options;
        _host = host?.Trim();
        _port = port;
        _username = username?.Trim();
        _password = password;
        _from = from?.Trim();
    }

    public async Task SendReservationReadyAsync(
        long readerId,
        long reservationId,
        string readerEmail,
        string readerName,
        string bookTitle,
        CancellationToken cancellationToken = default)
    {
        var subject = "Книга готова к выдаче";
        var message =
            $"{readerName}, забронированная книга «{bookTitle}» " +
            "готова к выдаче в библиотеке.";

        await using var db = new LibraryDbContext(_options);

        var notification = new Notification
        {
            ReaderId = readerId,
            ReservationId = reservationId,
            Subject = subject,
            Message = message,
            CreatedAt = DateTimeOffset.UtcNow,
            IsRead = false
        };

        if (IsSmtpConfigured())
        {
            try
            {
                using var smtp = new SmtpClient(_host!, _port)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(
                        _username,
                        _password)
                };

                using var mail = new MailMessage(
                    _from!,
                    readerEmail,
                    subject,
                    message);

                await smtp.SendMailAsync(
                    mail,
                    cancellationToken);

                notification.SentAt = DateTimeOffset.UtcNow;
            }
            catch
            {
                // При недоступном SMTP уведомление всё равно сохраняется в базе.
            }
        }

        db.Notifications.Add(notification);
        await db.SaveChangesAsync(cancellationToken);
    }

    private bool IsSmtpConfigured()
    {
        return !string.IsNullOrWhiteSpace(_host) &&
               _port > 0 &&
               !string.IsNullOrWhiteSpace(_username) &&
               !string.IsNullOrWhiteSpace(_password) &&
               !string.IsNullOrWhiteSpace(_from);
    }
}