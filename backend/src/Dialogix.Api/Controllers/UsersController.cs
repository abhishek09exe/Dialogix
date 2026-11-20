using Dialogix.Api.Contracts.Users;
using Dialogix.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dialogix.Api.Controllers;

// Minimal "find someone to chat with" support — required by the frontend to resolve an
// email address to a userId before creating a conversation. Protected by [Authorize] so
// only logged-in users can look anyone up at all (still reveals whether an email is
// registered, which is an acceptable trade-off for a learning project, but worth noting —
// a production app might rate-limit this or require an exact invite flow instead).
[Authorize]
[ApiController]
[Route("api/users")]
public class UsersController(DialogixDbContext db) : ControllerBase
{
    [HttpGet("by-email")]
    public async Task<ActionResult<UserLookupResponse>> GetByEmail([FromQuery] string email, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(new UserLookupResponse(user.Id, user.DisplayName, user.Email));
    }
}
