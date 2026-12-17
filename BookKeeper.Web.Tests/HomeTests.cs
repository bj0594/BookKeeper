using Bunit;
using Microsoft.Extensions.DependencyInjection;
using BookKeeper.Web.Api;
using BookKeeper.Web.Components.Pages;

namespace BookKeeper.Web.Tests;

// The start page: the way in for a visitor, and the way to the books for a user who is logged in.
public class HomeTests : BunitContext
{
    private readonly TokenStore _tokens = new();

    public HomeTests()
    {
        Services.AddSingleton(_tokens);
    }

    private List<string?> Buttons() =>
        Render<Home>().FindAll("a.button").Select(a => a.GetAttribute("href")).ToList();

    [Fact]
    public void Home_LoggedOut_ShowsLogInAndRegister()
    {
        // Act
        var buttons = Buttons();

        // Assert
        Assert.Equal(new string?[] { "login", "register" }, buttons);
    }
}
