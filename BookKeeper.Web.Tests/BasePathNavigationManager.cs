using Microsoft.AspNetCore.Components;

namespace BookKeeper.Web.Tests;

// The app as it runs on GitHub Pages, under /BookKeeper/. bUnit's own NavigationManager runs at the root,
// where "/login" and "login" end at the same address, so a test there can't tell them apart.
// The addresses are resolved against AppBaseUri, like the base href does. The base URI given to Initialize is the root,
// because NavigationManager refuses an address outside it, and the test must see where a wrong address ends.
public class BasePathNavigationManager : NavigationManager
{
    public const string AppBaseUri = "http://localhost/BookKeeper/";

    public BasePathNavigationManager()
    {
        Initialize("http://localhost/", AppBaseUri);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
        Uri = new Uri(new Uri(AppBaseUri), uri).ToString();
    }
}
