using Pniyot.Application.Requests.StatusChanges;
using Pniyot.Domain.Requests;

namespace Pniyot.UnitTests.Validation;

public sealed class StatusChangeValidatorTests
{
    private readonly BulkChangeStatusCommandValidator _bulk = new();

    [Fact]
    public void Single_change_requires_an_expected_version()
    {
        var result = new ChangeStatusCommandValidator().Validate(new ChangeStatusCommand(RequestStatus.Completed, 0));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ChangeStatusCommand.ExpectedVersion));
    }

    [Fact]
    public void Bulk_accepts_100_items()
    {
        var command = new BulkChangeStatusCommand(RequestStatus.Completed, Items(100));

        Assert.True(_bulk.Validate(command).IsValid);
    }

    [Fact]
    public void Bulk_rejects_more_than_100_items_and_empty_lists()
    {
        Assert.False(_bulk.Validate(new BulkChangeStatusCommand(RequestStatus.Completed, Items(101))).IsValid);
        Assert.False(_bulk.Validate(new BulkChangeStatusCommand(RequestStatus.Completed, [])).IsValid);
    }

    [Fact]
    public void Bulk_rejects_duplicate_ids()
    {
        var command = new BulkChangeStatusCommand(RequestStatus.Completed, [new(7, 1), new(7, 2)]);

        var result = _bulk.Validate(command);

        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("פעם אחת בלבד", StringComparison.Ordinal));
    }

    private static List<BulkStatusChangeItem> Items(int count) =>
        Enumerable.Range(1, count).Select(id => new BulkStatusChangeItem(id, 1)).ToList();
}
