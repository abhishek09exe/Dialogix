using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Dialogix.Api.Tests.TestHelpers;

public static class ControllerTestExtensions
{
    // Simulates "this request was authenticated as this user" by attaching a
    // ClaimsPrincipal with a 'sub' claim — the same claim our real JWTs carry —
    // to the controller's HttpContext, without needing a real token or HTTP pipeline.
    public static void ActAsUser(this ControllerBase controller, Guid userId)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString())
        ], authenticationType: "TestAuth");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }
}
