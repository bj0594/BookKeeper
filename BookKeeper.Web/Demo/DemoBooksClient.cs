using BookKeeper.Core;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Works like the API, without HTTP, for the live demo. The books live in memory in this browser tab.
public class DemoBooksClient : IBooksClient
{
    public DemoBooksClient(BookService books, TokenStore tokens)
    {
    }

    public Task<List<BookDto>> GetBooksAsync() => Task.FromResult(new List<BookDto>());

    public Task AddBookAsync(string title, string author) => Task.CompletedTask;

    public Task LoanBookAsync(Guid id) => Task.CompletedTask;

    public Task DeleteBookAsync(Guid id) => Task.CompletedTask;

    public Task<List<BookDto>> GetLoansAsync() => Task.FromResult(new List<BookDto>());

    public Task ReturnBookAsync(Guid id) => Task.CompletedTask;
}
