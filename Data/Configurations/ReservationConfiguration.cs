using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagementSystem.Data.Configurations;

public class ReservationConfiguration :
    IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable(
            "reservations",
            table => table.HasCheckConstraint(
                "CK_reservations_status",
                "status IN ('Активно', 'Выполнено', 'Отменено', 'Истекло')"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.BookId)
            .HasColumnName("book_id");

        builder.Property(x => x.ReaderId)
            .HasColumnName("reader_id");

        builder.Property(x => x.ReservationDate)
            .HasColumnName("reservation_date")
            .IsRequired();

        builder.Property(x => x.ExpirationDate)
            .HasColumnName("expiration_date")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CompletedAt)
            .HasColumnName("completed_at");

        builder.Property(x => x.CancelledAt)
            .HasColumnName("cancelled_at");

        builder.HasIndex(x => new { x.BookId, x.Status });

        builder.HasOne(x => x.Book)
            .WithMany(x => x.Reservations)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Reader)
            .WithMany(x => x.Reservations)
            .HasForeignKey(x => x.ReaderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}