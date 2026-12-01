namespace LibraryManagementSystem.Models;

public class Author
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public ICollection<Book> Books { get; set; } = new List<Book>();
}