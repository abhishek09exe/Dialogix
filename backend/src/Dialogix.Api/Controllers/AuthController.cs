using Dialogix.Api.Contracts.Auth;
using Dialogix.Domain.Abstractions;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    DialogixDbContext db,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var emailExists = await db.Users.AnyAsync(u => u.Email == request.Email, ct);
        if (emailExists)
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        var user = new User
        {
            Email = request.Email,
            DisplayName = request.DisplayName
        };
        // PasswordHasher implements PBKDF2 with a random per-password salt baked into the
        // output string itself, so we never store or compare plaintext passwords.
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var token = tokenService.GenerateAccessToken(user);
        return CreatedAtAction(nameof(Register), new AuthResponse(token.Value, token.ExpiresAtUtc, user.Id, user.DisplayName));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == request.Email, ct);

        // Deliberately generic message for both "no such user" and "wrong password" —
        // distinguishing them lets an attacker enumerate registered emails.
        if (user is null)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var token = tokenService.GenerateAccessToken(user);
        return Ok(new AuthResponse(token.Value, token.ExpiresAtUtc, user.Id, user.DisplayName));
    }
}
