using BookKeeper.Core;
using BookKeeper.Core.Repository;
using BookKeeper.Web.Api;
using BookKeeper.Web.Demo;

namespace BookKeeper.Web.Tests;

// The live demo logs in without the API. The rules are the same as in AuthService.
public class DemoAuthClientTests
{
    private const string Username = "anna";
    private const string Password = "Secret-123";

    private readonly FakeUserRepository _users = new();
    private readonly TokenStore _tokens = new();
    private readonly DemoAuthClient _client;

    public DemoAuthClientTests()
    {
        _client = new DemoAuthClient(_users, _tokens);
    }

    [Fact]
    public async Task RegisterAsync_NewUser_ReturnsTrue()
    {
        // Act
        var registered = await _client.RegisterAsync(Username, Password, Roles.LibraryUser);

        // Assert
        Assert.True(registered);
    }

    [Fact]
    public async Task LoginAsync_RegisteredUser_SetsTokenAndRole()
    {
        // Arrange
        await _client.RegisterAsync(Username, Password, Roles.LibraryUser);

        // Act
        var loggedIn = await _client.LoginAsync(Username, Password);

        // Assert
        Assert.True(loggedIn);
        Assert.True(_tokens.IsLoggedIn);
        Assert.Equal(Roles.LibraryUser, _tokens.Role);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsFalse()
    {
        // Arrange
        await _client.RegisterAsync(Username, Password, Roles.LibraryUser);

        // Act
        var loggedIn = await _client.LoginAsync(Username, "wrong");

        // Assert
        Assert.False(loggedIn);
        Assert.False(_tokens.IsLoggedIn);
    }

    [Fact]
    public async Task RegisterAsync_NewUser_StoresOnlyTheHash()
    {
        // Act
        await _client.RegisterAsync(Username, Password, Roles.LibraryUser);

        // Assert
        var stored = _users.GetByUsername(Username)!.PasswordHash;
        Assert.NotEqual(Password, stored);
        Assert.DoesNotContain(Password, stored);
    }

    [Fact]
    public async Task RegisterAsync_TakenUsername_ReturnsFalse()
    {
        // Arrange
        await _client.RegisterAsync(Username, Password, Roles.LibraryUser);

        // Act
        var registered = await _client.RegisterAsync(Username, "Other-password-1", Roles.LibraryUser);

        // Assert
        Assert.False(registered);
    }

    [Fact]
    public async Task RegisterAsync_SecondLibrarian_ReturnsFalse()
    {
        // Arrange
        await _client.RegisterAsync(Username, Password, Roles.Librarian);

        // Act
        var registered = await _client.RegisterAsync("bob", Password, Roles.Librarian);

        // Assert
        Assert.False(registered);
    }
}
