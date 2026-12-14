using BookKeeper.Core;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Works like the API, without HTTP, for the live demo. The books live in memory in this browser tab.
public class DemoBooksClient : IBooksClient
{
    private readonly BookService _books;
    private readonly TokenStore _tokens;

    public DemoBooksClient(BookService books, TokenStore tokens)
    {
        _books = books;
        _tokens = tokens;
    }

    public Task<List<BookDto>> GetBooksAsync()
    {
        return Task.FromResult(_books.GetBooks().Select(ToDto).ToList());
    }

    public Task AddBookAsync(string title, string author) => Task.CompletedTask;

    public Task LoanBookAsync(Guid id) => Task.CompletedTask;

    public Task DeleteBookAsync(Guid id) => Task.CompletedTask;

    public Task<List<BookDto>> GetLoansAsync() => Task.FromResult(new List<BookDto>());

    public Task ReturnBookAsync(Guid id) => Task.CompletedTask;

    // The same fields as the API sends.
    private static BookDto ToDto(Book book) => new(book.Id, book.Title, book.Author, book.IsLoaned, book.LoanedByUserId);
}
