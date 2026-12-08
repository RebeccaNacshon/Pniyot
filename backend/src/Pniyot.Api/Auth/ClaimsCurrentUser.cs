using Microsoft.IdentityModel.JsonWebTokens;
using Pniyot.Application.Common;

namespace Pniyot.Api.Auth;

// The history shows who changed a request, so it uses the display name from the signed token,
// never a value the client could type in.
public sealed class ClaimsCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string Name =>
        accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Name)?.Value
        ?? throw new InvalidOperationException("No signed-in user on this request.");
}
