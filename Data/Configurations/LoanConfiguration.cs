using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagementSystem.Data.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable(
            "loans",
            table => table.HasCheckConstraint(
                "CK_loans_status",
                "status IN ('На руках', 'Возвращена', 'Просрочена')"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.BookId)
            .HasColumnName("book_id");

        builder.Property(x => x.ReaderId)
            .HasColumnName("reader_id");

        builder.Property(x => x.IssueDate)
            .HasColumnName("issue_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.DueDate)
            .HasColumnName("due_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.ReturnDate)
            .HasColumnName("return_date")
            .HasColumnType("date");

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(x => new { x.BookId, x.Status });

        builder.HasOne(x => x.Book)
            .WithMany(x => x.Loans)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Reader)
            .WithMany(x => x.Loans)
            .HasForeignKey(x => x.ReaderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}