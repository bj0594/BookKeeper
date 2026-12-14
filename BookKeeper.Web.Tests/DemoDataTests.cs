using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The live demo starts with two accounts and a few books, so a visitor can try both roles at once.
public class DemoDataTests
{
    private readonly BookService _books = new(new FakeBookRepository());
    private readonly FakeUserRepository _users = new();

    [Theory]
    [InlineData("librarian")]
    [InlineData("reader")]
    public async Task Fill_DemoAccount_CanLogIn(string username)
    {
        // Arrange
        DemoData.Fill(_books, _users);
        var auth = new DemoAuthClient(_users, new TokenStore());

        // Act
        var loggedIn = await auth.LoginAsync(username, "demo");

        // Assert
        Assert.True(loggedIn);
    }

    [Fact]
    public void Fill_Books_OneIsLoanedByTheReader()
    {
        // Act
        DemoData.Fill(_books, _users);

        // Assert
        Assert.Equal(5, _books.GetBooks().Count);
        var reader = _users.GetByUsername("reader")!;
        Assert.Single(_books.GetLoans(reader.Id));
    }
}
