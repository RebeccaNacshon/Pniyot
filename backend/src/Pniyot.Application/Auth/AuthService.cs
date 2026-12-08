using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Common;

namespace Pniyot.Application.Auth;

public sealed class AuthService(IPniyotDbContext db, IPasswordHasher passwords, ITokenService tokens)
{
    // Returns null for an unknown user and for a wrong password alike,
    // so the response does not reveal which user names exist.
    public async Task<LoginResponse?> LoginAsync(LoginCommand command, CancellationToken ct)
    {
        var userName = command.UserName.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.UserName == userName, ct);

        if (user is null || !passwords.Verify(command.Password, user.PasswordHash))
        {
            return null;
        }

        var (token, expiresAt) = tokens.CreateToken(user.UserName, user.DisplayName);
        return new LoginResponse(token, expiresAt, user.UserName, user.DisplayName);
    }
}
