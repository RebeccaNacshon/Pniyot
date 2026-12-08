namespace Pniyot.Domain.Users;

public sealed class User
{
    public const int UserNameMaxLength = 50;
    public const int DisplayNameMaxLength = 100;

    public int Id { get; private set; }
    public string UserName { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;

    private User() { }

    public static User Create(string userName, string displayName, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        return new User
        {
            UserName = userName.Trim().ToLowerInvariant(),
            DisplayName = displayName.Trim(),
            PasswordHash = passwordHash,
        };
    }
}
