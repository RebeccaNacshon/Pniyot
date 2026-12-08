using Pniyot.Domain.Requests;

namespace Pniyot.UnitTests.Domain;

public sealed class RequestStatusTests
{
    private static readonly DateTime CreatedAt = new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = CreatedAt.AddHours(3);

    private static Request NewRequest() =>
        Request.Create("Work permit renewal", "Acme Ltd", "Permit expires next month.", RequestPriority.High, "Dana", CreatedAt);

    [Fact]
    public void Create_starts_as_New_with_matching_timestamps()
    {
        var request = NewRequest();

        Assert.Equal(RequestStatus.New, request.Status);
        Assert.Equal(CreatedAt, request.CreatedAt);
        Assert.Equal(CreatedAt, request.UpdatedAt);
        Assert.Empty(request.DomainEvents);
    }

    [Fact]
    public void ChangeStatus_allowed_transition_updates_status_timestamp_and_raises_event()
    {
        var request = NewRequest();

        request.ChangeStatus(RequestStatus.InProgress, "Yossi", Later);

        Assert.Equal(RequestStatus.InProgress, request.Status);
        Assert.Equal(Later, request.UpdatedAt);
        var raised = Assert.IsType<RequestStatusChanged>(Assert.Single(request.DomainEvents));
        Assert.Equal(RequestStatus.New, raised.PreviousStatus);
        Assert.Equal(RequestStatus.InProgress, raised.NewStatus);
        Assert.Equal("Yossi", raised.ChangedBy);
        Assert.Equal(Later, raised.ChangedAt);
    }

    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.Waiting)]
    [InlineData(RequestStatus.New, RequestStatus.New)]
    public void ChangeStatus_disallowed_transition_throws_and_changes_nothing(RequestStatus from, RequestStatus to)
    {
        var request = NewRequest();
        Assert.Equal(from, request.Status);

        var ex = Assert.Throws<InvalidStatusTransitionException>(() => request.ChangeStatus(to, "Yossi", Later));

        Assert.Equal(from, ex.From);
        Assert.Equal(to, ex.To);
        Assert.Equal(from, request.Status);
        Assert.Equal(CreatedAt, request.UpdatedAt);
        Assert.Empty(request.DomainEvents);
    }

    [Fact]
    public void Completed_is_a_final_state()
    {
        var request = NewRequest();
        request.ChangeStatus(RequestStatus.Completed, "Yossi", Later);

        foreach (var target in Enum.GetValues<RequestStatus>())
        {
            Assert.Throws<InvalidStatusTransitionException>(() => request.ChangeStatus(target, "Yossi", Later));
        }
    }

    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.InProgress, true)]
    [InlineData(RequestStatus.New, RequestStatus.Completed, true)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Waiting, true)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Completed, true)]
    [InlineData(RequestStatus.Waiting, RequestStatus.InProgress, true)]
    [InlineData(RequestStatus.Waiting, RequestStatus.Completed, true)]
    [InlineData(RequestStatus.New, RequestStatus.Waiting, false)]
    [InlineData(RequestStatus.Waiting, RequestStatus.New, false)]
    [InlineData(RequestStatus.Completed, RequestStatus.InProgress, false)]
    public void Transition_table_matches_the_documented_workflow(RequestStatus from, RequestStatus to, bool allowed) =>
        Assert.Equal(allowed, StatusTransitions.IsAllowed(from, to));
}
