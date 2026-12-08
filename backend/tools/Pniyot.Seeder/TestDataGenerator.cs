using Bogus;
using Pniyot.Domain.Requests;

namespace Pniyot.Seeder;

public sealed record SeedRequest(
    int Id, string Title, string OrganizationName, string Description, RequestStatus Status, RequestPriority Priority,
    string? AssignedTo, DateTime CreatedAt, DateTime UpdatedAt);

public sealed record SeedStatusChange(
    int RequestId, RequestStatus PreviousStatus, RequestStatus NewStatus, DateTime ChangedAt, string ChangedBy);

public sealed record SeedUser(string UserName, string DisplayName);

public sealed class TestDataGenerator(int randomSeed, DateTime anchorUtc)
{
    // Everyone signs in with this password in the demo; see the README.
    public const string DemoPassword = "Pniyot2026!";

    public static readonly SeedUser[] DemoUsers =
    [
        new("dana", "Dana Levi"),
        new("yossi", "Yossi Cohen"),
        new("noa", "Noa Mizrahi"),
        new("avi", "Avi Peretz"),
    ];

    private const int HistoryDays = 730;

    private static readonly string[] Subjects =
    [
        "Work permit renewal", "Employer registration update", "Salary report correction",
        "Foreign worker quota request", "Change of company address", "Pension fund transfer",
        "Annual compliance report", "Business license inquiry", "Employee dismissal notice",
        "Subsidy eligibility check", "Training program approval", "Safety inspection appeal",
        "Payroll data correction", "New branch registration", "Collective agreement filing",
    ];

    private readonly Faker _faker = new("en") { Random = new Randomizer(randomSeed) };

    public (IReadOnlyList<SeedRequest> Requests, IReadOnlyList<SeedStatusChange> Changes) Generate(int count)
    {
        var organizations = Enumerable.Range(0, 400).Select(_ => _faker.Company.CompanyName()).Distinct().ToArray();
        // The demo users are handlers too, so after signing in they find requests assigned to them.
        var handlers = DemoUsers.Select(u => u.DisplayName)
            .Concat(Enumerable.Range(0, 26).Select(_ => _faker.Name.FullName()))
            .Distinct()
            .ToArray();

        var requests = new List<SeedRequest>(count);
        var changes = new List<SeedStatusChange>(count * 2);

        for (var id = 1; id <= count; id++)
        {
            var createdAt = anchorUtc.AddDays(-_faker.Random.Double(0, HistoryDays)).TruncateToMilliseconds();
            var assignedTo = _faker.Random.Bool(0.1f) ? null : _faker.PickRandom(handlers);
            var finalStatus = PickStatus();

            var path = BuildPath(finalStatus);
            var at = createdAt;
            foreach (var (from, to) in path)
            {
                at = NextMoment(at);
                changes.Add(new SeedStatusChange(id, from, to, at, assignedTo ?? _faker.PickRandom(handlers)));
            }

            var subject = _faker.PickRandom(Subjects);
            var organization = _faker.PickRandom(organizations);
            requests.Add(new SeedRequest(
                id,
                $"{subject} #{_faker.Random.Number(1000, 99999)}",
                organization,
                Describe(subject, organization),
                finalStatus,
                _faker.Random.WeightedRandom(
                    [RequestPriority.Low, RequestPriority.Medium, RequestPriority.High], [0.3f, 0.5f, 0.2f]),
                assignedTo,
                createdAt,
                UpdatedAt: at));
        }

        return (requests, changes);
    }

    private string Describe(string subject, string organization) =>
        $"{organization} asks for: {subject.ToLowerInvariant()}. " +
        $"Contact: {_faker.Name.FullName()}, {_faker.Phone.PhoneNumber("05#-###-####")}. " +
        $"Documents attached: {_faker.Random.Number(0, 5)}.";

    private RequestStatus PickStatus() => _faker.Random.WeightedRandom(
        [RequestStatus.New, RequestStatus.InProgress, RequestStatus.Waiting, RequestStatus.Completed],
        [0.2f, 0.25f, 0.15f, 0.4f]);

    private List<(RequestStatus From, RequestStatus To)> BuildPath(RequestStatus target)
    {
        var path = new List<(RequestStatus, RequestStatus)>();
        var current = RequestStatus.New;

        while (current != target)
        {
            var next = NextStep(current, target);
            if (!StatusTransitions.IsAllowed(current, next))
            {
                throw new InvalidOperationException($"Generator produced an illegal transition {current} -> {next}.");
            }

            path.Add((current, next));
            current = next;
        }

        return path;
    }

    private RequestStatus NextStep(RequestStatus current, RequestStatus target) => (current, target) switch
    {
        (RequestStatus.New, RequestStatus.Completed) when _faker.Random.Bool(0.1f) => RequestStatus.Completed,
        (RequestStatus.New, _) => RequestStatus.InProgress,
        (RequestStatus.InProgress, RequestStatus.Waiting) => RequestStatus.Waiting,
        (RequestStatus.InProgress, RequestStatus.Completed) => _faker.Random.Bool(0.3f) ? RequestStatus.Waiting : RequestStatus.Completed,
        (RequestStatus.InProgress, RequestStatus.InProgress) => RequestStatus.InProgress,
        (RequestStatus.Waiting, RequestStatus.Completed) => _faker.Random.Bool(0.5f) ? RequestStatus.InProgress : RequestStatus.Completed,
        (RequestStatus.Waiting, _) => RequestStatus.InProgress,
        _ => throw new InvalidOperationException($"No path from {current} to {target}."),
    };

    private DateTime NextMoment(DateTime after)
    {
        var remaining = (anchorUtc - after).TotalHours;
        var step = remaining <= 0 ? 0 : _faker.Random.Double(0, Math.Min(remaining, 24 * 14));
        return after.AddHours(step).TruncateToMilliseconds();
    }
}

internal static class DateTimeExtensions
{
    public static DateTime TruncateToMilliseconds(this DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerMillisecond), DateTimeKind.Utc);
}
