using FluentValidation;

namespace Pniyot.Application.Auth;

public sealed record LoginCommand(string UserName, string Password);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, string UserName, string DisplayName);

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    // Every attempt costs a slow hash, so an enormous password must not be accepted just to be hashed.
    public const int MaxPasswordLength = 256;

    public LoginCommandValidator()
    {
        RuleFor(c => c.UserName).NotEmpty().WithMessage("יש להזין שם משתמש.");
        RuleFor(c => c.Password).NotEmpty().WithMessage("יש להזין סיסמה.")
            .MaximumLength(MaxPasswordLength).WithMessage($"הסיסמה יכולה להכיל עד {MaxPasswordLength} תווים.");
    }
}
