namespace Pniyot.Seeder;

public sealed record SeedOptions(int Count, int RandomSeed, bool Reset, DateTime AnchorUtc, bool AllowDemoData = false)
{
    public const int DefaultCount = 100_000;
    public const int DefaultRandomSeed = 42;

    public static SeedOptions Parse(string[] args)
    {
        var count = DefaultCount;
        var seed = DefaultRandomSeed;
        var reset = false;
        var allowDemoData = false;
        var anchor = DateTime.UtcNow.Date;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--count": count = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
                case "--seed": seed = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
                case "--reset": reset = true; break;
                case "--allow-demo-data": allowDemoData = true; break;
                case "--anchor":
                    anchor = DateTime.SpecifyKind(DateTime.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
                    break;
                default: throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(args), "--count must be positive.");
        return new SeedOptions(count, seed, reset, anchor, allowDemoData);
    }
}
