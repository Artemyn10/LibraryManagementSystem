using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagementSystem.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable(
            "books",
            table => table.HasCheckConstraint(
                "CK_books_available_copies",
                "available_copies >= 0 AND available_copies <= total_copies"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.ISBN)
            .HasColumnName("isbn")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.AuthorId)
            .HasColumnName("author_id");

        builder.Property(x => x.GenreId)
            .HasColumnName("genre_id");

        builder.Property(x => x.PublicationYear)
            .HasColumnName("publication_year");

        builder.Property(x => x.TotalCopies)
            .HasColumnName("total_copies");

        builder.Property(x => x.AvailableCopies)
            .HasColumnName("available_copies");

        builder.Property(x => x.IsArchived)
            .HasColumnName("is_archived")
            .HasDefaultValue(false);

        builder.HasIndex(x => x.ISBN)
            .IsUnique();

        builder.HasOne(x => x.Author)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Genre)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}