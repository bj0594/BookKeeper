using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using BookKeeper.Web.Api;
using BookKeeper.Web.Components.Layout;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The banner tells a visitor of the live demo how to log in.
public class DemoBannerTests : BunitContext
{
    private readonly FakeAuthClient _auth = new();

    public DemoBannerTests()
    {
        Services.AddSingleton<IAuthClient>(_auth);
    }

    [Fact]
    public void DemoBanner_DemoOn_ShowsTheAccounts()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));

        // Act
        var banner = Render<DemoBanner>();

        // Assert
        var text = banner.Find(".demo-banner").TextContent;
        Assert.Contains("librarian", text);
        Assert.Contains("reader", text);
        Assert.Contains("demo", text);
    }

    [Fact]
    public void DemoBanner_DemoOff_ShowsNothing()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(false));

        // Act
        var banner = Render<DemoBanner>();

        // Assert
        Assert.Empty(banner.FindAll(".demo-banner"));
    }

    [Fact]
    public void DemoBanner_LogInAsLibrarian_LogsInAndGoesToBooks()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        _auth.Succeeds = true;
        var banner = Render<DemoBanner>();

        // Act
        banner.Find("button.librarian").Click();

        // Assert
        Assert.Equal("librarian", _auth.LastUsername);
        Assert.Equal("demo", _auth.LastPassword);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "books", navigation.Uri);
    }

    [Fact]
    public void DemoBanner_LogInAsReader_LogsInAndGoesToBooks()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        _auth.Succeeds = true;
        var banner = Render<DemoBanner>();

        // Act
        banner.Find("button.reader").Click();

        // Assert
        Assert.Equal("reader", _auth.LastUsername);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "books", navigation.Uri);
    }

    [Fact]
    public void DemoBanner_LoggedIn_ShowsNoLoginButtons()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));

        // Act
        var banner = Render<DemoBanner>(p => p.Add(b => b.LoggedIn, true));

        // Assert
        Assert.Single(banner.FindAll(".demo-banner"));
        Assert.Empty(banner.FindAll("button"));
    }
}
