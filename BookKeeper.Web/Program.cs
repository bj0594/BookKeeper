using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;
using BookKeeper.Web.Components;
using BookKeeper.Web.Demo;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// The frontend runs in the browser (Blazor WebAssembly). wwwroot/index.html loads it, and Routes shows the pages in <div id="app">.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One TokenStore for the app, which runs in one browser tab. The auth client logs in and fills it.
builder.Services.AddScoped<TokenStore>();

// Demo is true only in the live demo on GitHub Pages: pages.yml writes it to wwwroot/appsettings.json.
var demo = bool.TryParse(builder.Configuration["Demo"], out var isOn) && isOn;
builder.Services.AddSingleton(new DemoMode(demo));

if (demo)
{
    // No API: the pages get the demo clients, which use BookService from Core with the books and users in memory.
    // They are filled here each time the page loads, so a reload starts the demo over.
    var books = new BookService(new FakeBookRepository());
    var users = new FakeUserRepository();
    DemoData.Fill(books, users);
    builder.Services.AddSingleton(books);
    builder.Services.AddSingleton<IUserRepository>(users);
    builder.Services.AddScoped<IBooksClient, DemoBooksClient>();
    builder.Services.AddScoped<IAuthClient, DemoAuthClient>();
}
else
{
    // ApiBaseUrl in wwwroot/appsettings.json is the address of the API. The browser calls it directly, so the API allows
    // the frontend's address (CORS). Transient: each page gets a new BooksClient, which reads the token when it is created.
    var api = new Uri(builder.Configuration["ApiBaseUrl"]!);
    builder.Services.AddTransient(_ => new HttpClient { BaseAddress = api });
    builder.Services.AddTransient<IBooksClient, BooksClient>();
    builder.Services.AddTransient<IAuthClient, AuthClient>();
}

await builder.Build().RunAsync();
