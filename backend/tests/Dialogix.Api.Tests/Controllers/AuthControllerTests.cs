using Dialogix.Api.Contracts.Auth;
using Dialogix.Api.Controllers;
using Dialogix.Api.Tests.TestHelpers;
using Dialogix.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Dialogix.Api.Tests.Controllers;

public class AuthControllerTests
{
    private static AuthController CreateController(out Dialogix.Infrastructure.Persistence.DialogixDbContext db)
    {
        db = InMemoryDbContextFactory.Create();
        return new AuthController(db, new PasswordHasher<User>(), new FakeTokenService());
    }

    [Fact]
    public async Task Register_WithNewEmail_ReturnsCreatedWithToken()
    {
        var sut = CreateController(out _);
        var request = new RegisterRequest("new@dialogix.local", "New Person", "Password123!");

        var result = await sut.Register(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var body = Assert.IsType<AuthResponse>(created.Value);
        Assert.Equal("New Person", body.DisplayName);
        Assert.NotEmpty(body.AccessToken);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsConflict()
    {
        var sut = CreateController(out var db);
        db.Users.Add(new User { Email = "taken@dialogix.local", DisplayName = "Existing", PasswordHash = "x" });
        await db.SaveChangesAsync();

        var request = new RegisterRequest("taken@dialogix.local", "Someone Else", "Password123!");
        var result = await sut.Register(request, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsOkWithToken()
    {
        var sut = CreateController(out var db);
        var hasher = new PasswordHasher<User>();
        var user = new User { Email = "known@dialogix.local", DisplayName = "Known User" };
        user.PasswordHash = hasher.HashPassword(user, "CorrectPassword1!");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await sut.Login(new LoginRequest("known@dialogix.local", "CorrectPassword1!"), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<AuthResponse>(ok.Value);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var sut = CreateController(out var db);
        var hasher = new PasswordHasher<User>();
        var user = new User { Email = "known2@dialogix.local", DisplayName = "Known User" };
        user.PasswordHash = hasher.HashPassword(user, "CorrectPassword1!");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await sut.Login(new LoginRequest("known2@dialogix.local", "WrongPassword!"), CancellationToken.None);

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        var sut = CreateController(out _);

        var result = await sut.Login(new LoginRequest("nobody@dialogix.local", "whatever"), CancellationToken.None);

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }
}
