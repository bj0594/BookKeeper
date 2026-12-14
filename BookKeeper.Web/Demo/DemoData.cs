using BookKeeper.Core;
using BookKeeper.Core.Repository;

namespace BookKeeper.Web.Demo;

// The library the live demo starts with. Program.cs fills it each time the page loads, so a reload starts the demo over.
public static class DemoData
{
    public const string LibrarianName = "librarian";
    public const string ReaderName = "reader";
    public const string Password = "demo";

    public static void Fill(BookService books, IUserRepository users)
    {
        users.Add(new User { Id = Guid.NewGuid(), Username = LibrarianName, PasswordHash = DemoAuthClient.Hash(Password), Role = Roles.Librarian });
        var reader = new User { Id = Guid.NewGuid(), Username = ReaderName, PasswordHash = DemoAuthClient.Hash(Password), Role = Roles.LibraryUser };
        users.Add(reader);

        books.AddBook("Dune", "Frank Herbert");
        books.AddBook("1984", "George Orwell");
        books.AddBook("Pride and Prejudice", "Jane Austen");
        books.AddBook("Brave New World", "Aldous Huxley");
        var hobbit = books.AddBook("The Hobbit", "J. R. R. Tolkien");
        books.LoanBook(hobbit.Id, reader.Id);
    }
}
