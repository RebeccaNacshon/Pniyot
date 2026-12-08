namespace Pniyot.Application.Auth;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(string userName, string displayName);
}
