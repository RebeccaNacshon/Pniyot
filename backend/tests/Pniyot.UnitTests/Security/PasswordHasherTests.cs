using Pniyot.Infrastructure.Security;

namespace Pniyot.UnitTests.Security;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Correct_password_matches_its_hash()
    {
        var hash = _hasher.Hash("Pniyot2026!");

        Assert.True(_hasher.Verify("Pniyot2026!", hash));
    }

    [Fact]
    public void Wrong_password_does_not_match()
    {
        var hash = _hasher.Hash("Pniyot2026!");

        Assert.False(_hasher.Verify("pniyot2026!", hash));
    }

    [Fact]
    public void Same_password_gets_a_different_hash_each_time()
    {
        Assert.NotEqual(_hasher.Hash("Pniyot2026!"), _hasher.Hash("Pniyot2026!"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("abc.def.ghi")]
    [InlineData("1000.***.***")]
    public void Malformed_hash_never_matches(string hash)
    {
        Assert.False(_hasher.Verify("Pniyot2026!", hash));
    }
}
