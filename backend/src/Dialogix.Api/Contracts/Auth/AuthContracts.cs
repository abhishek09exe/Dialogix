using System.ComponentModel.DataAnnotations;

namespace Dialogix.Api.Contracts.Auth;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(1), MaxLength(100)] string DisplayName,
    [Required, MinLength(8)] string Password);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, Guid UserId, string DisplayName);
