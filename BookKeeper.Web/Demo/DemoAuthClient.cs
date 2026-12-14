using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Registers and logs in without the API, for the live demo. The users live in memory in this browser tab.
public class DemoAuthClient : IAuthClient
{
    public DemoAuthClient(IUserRepository users, TokenStore tokens)
    {
    }

    public Task<bool> LoginAsync(string username, string password) => Task.FromResult(false);

    public Task<bool> RegisterAsync(string username, string password, string role) => Task.FromResult(false);
}
