using System.Net;
using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The live demo works on the books without the API. The rules come from BookService.
public class DemoBooksClientTests
{
    private readonly BookService _books = new(new FakeBookRepository());
    private readonly TokenStore _tokens = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DemoBooksClient _client;

    public DemoBooksClientTests()
    {
        _client = new DemoBooksClient(_books, _tokens);
    }

    // Logs in like DemoAuthClient does: the token is the user id.
    private void LogIn(string role)
    {
        _tokens.Token = _userId.ToString();
        _tokens.Role = role;
    }

    [Fact]
    public async Task GetBooksAsync_Librarian_ReturnsEveryBook()
    {
        // Arrange
        LogIn(Roles.Librarian);
        var dune = _books.AddBook("Dune", "Frank Herbert");
        _books.AddBook("1984", "George Orwell");
        _books.LoanBook(dune.Id, Guid.NewGuid());

        // Act
        var books = await _client.GetBooksAsync();

        // Assert
        Assert.Equal(2, books.Count);
        Assert.True(books.Single(b => b.Id == dune.Id).IsLoaned);
    }

    [Fact]
    public async Task GetBooksAsync_LibraryUser_ReturnsOnlyAvailable()
    {
        // Arrange
        LogIn(Roles.LibraryUser);
        var dune = _books.AddBook("Dune", "Frank Herbert");
        _books.AddBook("1984", "George Orwell");
        _books.LoanBook(dune.Id, Guid.NewGuid());

        // Act
        var books = await _client.GetBooksAsync();

        // Assert
        Assert.Equal("1984", Assert.Single(books).Title);
    }

    [Fact]
    public async Task AddBookAsync_NewBook_IsInTheLibrary()
    {
        // Arrange
        LogIn(Roles.Librarian);

        // Act
        await _client.AddBookAsync("Dune", "Frank Herbert");

        // Assert
        Assert.Equal("Dune", Assert.Single(_books.GetBooks()).Title);
    }

    [Fact]
    public async Task LoanBookAsync_AvailableBook_IsInTheLoans()
    {
        // Arrange
        LogIn(Roles.LibraryUser);
        var dune = _books.AddBook("Dune", "Frank Herbert");

        // Act
        await _client.LoanBookAsync(dune.Id);

        // Assert
        var loans = await _client.GetLoansAsync();
        Assert.Equal(dune.Id, Assert.Single(loans).Id);
    }

    [Fact]
    public async Task ReturnBookAsync_OwnLoan_IsNoLongerLoaned()
    {
        // Arrange
        LogIn(Roles.LibraryUser);
        var dune = _books.AddBook("Dune", "Frank Herbert");
        _books.LoanBook(dune.Id, _userId);

        // Act
        await _client.ReturnBookAsync(dune.Id);

        // Assert
        Assert.Empty(_books.GetLoans(_userId));
    }

    [Fact]
    public async Task DeleteBookAsync_AvailableBook_IsRemoved()
    {
        // Arrange
        LogIn(Roles.Librarian);
        var dune = _books.AddBook("Dune", "Frank Herbert");

        // Act
        await _client.DeleteBookAsync(dune.Id);

        // Assert
        Assert.Empty(_books.GetBooks());
    }

    [Fact]
    public async Task DeleteBookAsync_LoanedBook_ThrowsConflictWithMessage()
    {
        // Arrange
        LogIn(Roles.Librarian);
        var dune = _books.AddBook("Dune", "Frank Herbert");
        _books.LoanBook(dune.Id, Guid.NewGuid());

        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.DeleteBookAsync(dune.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Equal("Book must be returned before deleting.", ex.Message);
    }
}
