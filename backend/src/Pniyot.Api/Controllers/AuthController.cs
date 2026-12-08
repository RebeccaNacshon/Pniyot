using Microsoft.AspNetCore.Mvc;
using Pniyot.Application.Auth;

namespace Pniyot.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<LoginResponse>> Login(LoginCommand command, CancellationToken ct)
    {
        var response = await auth.LoginAsync(command, ct);
        if (response is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "ההתחברות נכשלה",
                detail: "שם המשתמש או הסיסמה שגויים.");
        }

        return response;
    }
}
