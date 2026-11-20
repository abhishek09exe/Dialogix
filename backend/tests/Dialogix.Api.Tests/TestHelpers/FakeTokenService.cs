using Dialogix.Domain.Abstractions;
using Dialogix.Domain.Entities;

namespace Dialogix.Api.Tests.TestHelpers;

// A fake ITokenService so tests don't need real JWT signing-key configuration —
// we're testing controller logic here, not the token service itself.
public class FakeTokenService : ITokenService
{
    public AccessToken GenerateAccessToken(User user) => new("fake-token-for-" + user.Id, DateTime.UtcNow.AddHours(1));
}
