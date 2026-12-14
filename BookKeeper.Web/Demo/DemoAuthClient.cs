using System.Security.Cryptography;
using System.Text;
using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;

namespace BookKeeper.Web.Demo;

// Registers and logs in without the API, for the live demo. The users live in memory in this browser tab.
// The rules are the same as in AuthService: a username can be used once, and there can only be one librarian.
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
        if (user is null || user.PasswordHash != Hash(password))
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
        if (_users.GetByUsername(username) is not null || (role == Roles.Librarian && _users.HasRole(Roles.Librarian)))
        {
            return Task.FromResult(false);
        }

        _users.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = Hash(password), Role = role });
        return Task.FromResult(true);
    }

    // SHA-256 is enough here, because the demo users only live in this tab. The API uses BCrypt.
    public static string Hash(string password) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
}
