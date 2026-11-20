using Dialogix.Domain.Entities;

namespace Dialogix.Domain.Abstractions;

public record AccessToken(string Value, DateTime ExpiresAtUtc);

// Lives in Domain as a pure contract (no JWT-library dependency here) so that
// Infrastructure can implement it however it likes without Domain caring how.
public interface ITokenService
{
    AccessToken GenerateAccessToken(User user);
}
