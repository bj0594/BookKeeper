using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using BookKeeper.Web.Api;
using BookKeeper.Web.Components.Pages;

namespace BookKeeper.Web.Tests;

// Renders LoginPage with the fake auth client.
public class LoginPageTests : BunitContext
{
    private readonly FakeAuthClient _auth = new();

    public LoginPageTests()
    {
        Services.AddSingleton<IAuthClient>(_auth);
        Services.AddSingleton<NavigationManager>(new BasePathNavigationManager());
    }

    [Fact]
    public void LoginPage_WrongPassword_ShowsError()
    {
        // Arrange
        _auth.Succeeds = false;
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.NotNull(page.Find(".error")));
    }

    [Fact]
    public void LoginPage_ValidLogin_GoesToBooks()
    {
        // Arrange
        _auth.Succeeds = true;
        var navigation = Services.GetRequiredService<NavigationManager>();
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(BasePathNavigationManager.AppBaseUri + "books", navigation.Uri));
    }
}
