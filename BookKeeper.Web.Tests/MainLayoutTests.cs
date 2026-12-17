using Bunit;
using Microsoft.Extensions.DependencyInjection;
using BookKeeper.Web.Api;
using BookKeeper.Web.Components.Layout;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The shelf at the top: only the links the user can use now.
public class MainLayoutTests : BunitContext
{
    private readonly TokenStore _tokens = new();

    public MainLayoutTests()
    {
        Services.AddSingleton(_tokens);
        Services.AddSingleton(new DemoMode(false));
        Services.AddSingleton<IAuthClient>(new FakeAuthClient());
    }

    private List<string?> Links()
    {
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));
        return layout.FindAll("nav a").Select(a => a.GetAttribute("href")).ToList();
    }

    [Fact]
    public void MainLayout_LoggedOut_ShowsOnlyTheName()
    {
        // Act
        var links = Links();

        // Assert: the start page and the login page have Log in and Register themselves
        Assert.Equal(new string?[] { "" }, links);
    }

    [Fact]
    public void MainLayout_Librarian_ShowsBooksAndLogOut()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = "Librarian";

        // Act
        var links = Links();

        // Assert
        Assert.Equal(new string?[] { "", "books", "logout" }, links);
    }

    [Fact]
    public void MainLayout_LibraryUser_ShowsBooksLoansAndLogOut()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = "LibraryUser";

        // Act
        var links = Links();

        // Assert
        Assert.Equal(new string?[] { "", "books", "loans", "logout" }, links);
    }
}
