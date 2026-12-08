using Pniyot.Domain.Requests;
using Pniyot.Seeder;

namespace Pniyot.UnitTests.Seeding;

public sealed class TestDataGeneratorTests
{
    private static readonly DateTime Anchor = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Same_seed_produces_identical_data()
    {
        var first = new TestDataGenerator(42, Anchor).Generate(500);
        var second = new TestDataGenerator(42, Anchor).Generate(500);

        Assert.Equal(first.Requests, second.Requests);
        Assert.Equal(first.Changes, second.Changes);
    }

    [Fact]
    public void Seeded_history_follows_the_workflow_and_ends_at_the_current_status()
    {
        var (requests, changes) = new TestDataGenerator(7, Anchor).Generate(2_000);
        var historyByRequest = changes.ToLookup(c => c.RequestId);

        foreach (var request in requests)
        {
            var history = historyByRequest[request.Id].ToList();
            var status = RequestStatus.New;
            var previousAt = request.CreatedAt;

            foreach (var change in history)
            {
                Assert.Equal(status, change.PreviousStatus);
                Assert.True(StatusTransitions.IsAllowed(change.PreviousStatus, change.NewStatus));
                Assert.True(change.ChangedAt >= previousAt);
                status = change.NewStatus;
                previousAt = change.ChangedAt;
            }

            Assert.Equal(request.Status, status);
            Assert.Equal(previousAt, request.UpdatedAt);
            Assert.True(request.UpdatedAt <= Anchor);
        }
    }
}
