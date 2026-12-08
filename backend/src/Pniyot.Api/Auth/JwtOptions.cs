using System.ComponentModel.DataAnnotations;

namespace Pniyot.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = "pniyot";

    [Required]
    public string Audience { get; init; } = "pniyot-web";

    // HMAC-SHA256 needs a key of at least 256 bits.
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = "";

    [Range(1, 24 * 60)]
    public int ExpiryMinutes { get; init; } = 480;
}
