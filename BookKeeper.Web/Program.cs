using BookKeeper.Web.Api;
using BookKeeper.Web.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// The frontend runs in the browser (Blazor WebAssembly). wwwroot/index.html loads it, and Routes shows the pages in <div id="app">.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One TokenStore for the app, which runs in one browser tab. AuthClient logs in and fills it.
builder.Services.AddScoped<TokenStore>();

// ApiBaseUrl in wwwroot/appsettings.json is the address of the API. The browser calls it directly, so the API allows
// the frontend's address (CORS). Transient: each page gets a new BooksClient, which reads the token when it is created.
var api = new Uri(builder.Configuration["ApiBaseUrl"]!);
builder.Services.AddTransient(_ => new HttpClient { BaseAddress = api });
builder.Services.AddTransient<IBooksClient, BooksClient>();
builder.Services.AddTransient<IAuthClient, AuthClient>();

await builder.Build().RunAsync();
