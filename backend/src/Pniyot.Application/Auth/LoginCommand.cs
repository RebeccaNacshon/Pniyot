using FluentValidation;

namespace Pniyot.Application.Auth;

public sealed record LoginCommand(string UserName, string Password);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, string UserName, string DisplayName);

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(c => c.UserName).NotEmpty().WithMessage("יש להזין שם משתמש.");
        RuleFor(c => c.Password).NotEmpty().WithMessage("יש להזין סיסמה.");
    }
}
