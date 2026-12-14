using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Registers and logs in without the API, for the live demo. The users live in memory in this browser tab.
public class DemoAuthClient : IAuthClient
{
    private readonly IUserRepository _users;
    private readonly TokenStore _tokens;

    public DemoAuthClient(IUserRepository users, TokenStore tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public Task<bool> LoginAsync(string username, string password)
    {
        var user = _users.GetByUsername(username);
        if (user is null || user.PasswordHash != password)
        {
            return Task.FromResult(false);
        }

        // There is no JWT in the demo. The token is the user id, which DemoBooksClient reads back.
        _tokens.Token = user.Id.ToString();
        _tokens.Role = user.Role;
        return Task.FromResult(true);
    }

    public Task<bool> RegisterAsync(string username, string password, string role)
    {
        _users.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = password, Role = role });
        return Task.FromResult(true);
    }
}
