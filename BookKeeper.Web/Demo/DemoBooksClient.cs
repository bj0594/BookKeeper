using System.Net;
using BookKeeper.Core;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Works like the API, without HTTP, for the live demo. The books live in memory in this browser tab.
// The rules come from BookService in Core, and the role decides what the user sees, as in BooksController.
// Only the error a page can reach in the demo is turned into an HttpRequestException: deleting a loaned book.
public class DemoBooksClient : IBooksClient
{
    private readonly BookService _books;
    private readonly TokenStore _tokens;

    public DemoBooksClient(BookService books, TokenStore tokens)
    {
        _books = books;
        _tokens = tokens;
    }

    // DemoAuthClient puts the user id in the token.
    private Guid CurrentUserId => Guid.Parse(_tokens.Token!);

    public Task<List<BookDto>> GetBooksAsync()
    {
        // The librarian sees every book, and a library user only the available ones, as in BooksController.
        var books = _tokens.Role == Roles.Librarian ? _books.GetBooks() : _books.GetAvailableBooks();
        return Task.FromResult(books.Select(ToDto).ToList());
    }

    public Task AddBookAsync(string title, string author)
    {
        _books.AddBook(title, author);
        return Task.CompletedTask;
    }

    public Task LoanBookAsync(Guid id)
    {
        _books.LoanBook(id, CurrentUserId);
        return Task.CompletedTask;
    }

    public Task DeleteBookAsync(Guid id)
    {
        try
        {
            _books.DeleteBook(id);
        }
        catch (InvalidOperationException ex)
        {
            // The API answers 409 Conflict with the message, and BooksClient throws it like this, so the page shows it.
            throw new HttpRequestException(ex.Message, null, HttpStatusCode.Conflict);
        }

        return Task.CompletedTask;
    }

    public Task<List<BookDto>> GetLoansAsync()
    {
        return Task.FromResult(_books.GetLoans(CurrentUserId).Select(ToDto).ToList());
    }

    public Task ReturnBookAsync(Guid id)
    {
        _books.ReturnBook(id, CurrentUserId);
        return Task.CompletedTask;
    }

    // The same fields as the API sends.
    private static BookDto ToDto(Book book) => new(book.Id, book.Title, book.Author, book.IsLoaned, book.LoanedByUserId);
}
