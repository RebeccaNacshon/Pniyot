using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Common;

namespace Pniyot.Application.Auth;

public sealed class AuthService(IPniyotDbContext db, IPasswordHasher passwords, ITokenService tokens)
{
    // Hashed once, then used to check passwords of unknown users.
    private static string? s_unknownUserHash;

    // Returns null for an unknown user and for a wrong password alike,
    // so the response does not reveal which user names exist.
    public async Task<LoginResponse?> LoginAsync(LoginCommand command, CancellationToken ct)
    {
        var userName = command.UserName.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.UserName == userName, ct);

        if (user is null)
        {
            // Hash anyway, so an unknown user takes as long as a wrong password and timing reveals nothing.
            s_unknownUserHash ??= passwords.Hash(Guid.NewGuid().ToString());
            passwords.Verify(command.Password, s_unknownUserHash);
            return null;
        }

        if (!passwords.Verify(command.Password, user.PasswordHash))
        {
            return null;
        }

        var (token, expiresAt) = tokens.CreateToken(user.UserName, user.DisplayName);
        return new LoginResponse(token, expiresAt, user.UserName, user.DisplayName);
    }
}
