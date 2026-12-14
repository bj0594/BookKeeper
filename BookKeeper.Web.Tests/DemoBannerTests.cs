using Bunit;
using Microsoft.Extensions.DependencyInjection;
using BookKeeper.Web.Components.Layout;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The banner tells a visitor of the live demo how to log in.
public class DemoBannerTests : BunitContext
{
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
}
