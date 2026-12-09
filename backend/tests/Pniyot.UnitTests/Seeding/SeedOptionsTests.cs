using Pniyot.Seeder;

namespace Pniyot.UnitTests.Seeding;

public sealed class SeedOptionsTests
{
    [Fact]
    public void Demo_data_must_be_allowed_explicitly()
    {
        Assert.False(SeedOptions.Parse([]).AllowDemoData);
        Assert.True(SeedOptions.Parse(["--allow-demo-data"]).AllowDemoData);
    }
}
