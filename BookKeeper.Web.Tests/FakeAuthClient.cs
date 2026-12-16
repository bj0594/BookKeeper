using BookKeeper.Web.Api;

namespace BookKeeper.Web.Tests;

// Answers what the test asks for: Succeeds = true or false. LastUsername and LastPassword are the last login.
public class FakeAuthClient : IAuthClient
{
    public bool Succeeds { get; set; }
    public string? LastUsername { get; private set; }
    public string? LastPassword { get; private set; }

    public Task<bool> LoginAsync(string username, string password)
    {
        LastUsername = username;
        LastPassword = password;
        return Task.FromResult(Succeeds);
    }

    public Task<bool> RegisterAsync(string username, string password, string role) => Task.FromResult(Succeeds);
}
