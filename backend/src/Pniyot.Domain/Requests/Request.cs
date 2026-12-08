using Pniyot.Domain.Common;

namespace Pniyot.Domain.Requests;

public sealed class Request : AggregateRoot
{
    public const int TitleMaxLength = 200;
    public const int OrganizationNameMaxLength = 200;
    public const int AssignedToMaxLength = 100;
    public const int DescriptionMaxLength = 2000;

    public int Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string OrganizationName { get; private set; } = null!;
    public string? Description { get; private set; }
    public RequestStatus Status { get; private set; }
    public RequestPriority Priority { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public ulong Version { get; private set; }

    private Request() { }

    public static Request Create(
        string title,
        string organizationName,
        string? description,
        RequestPriority priority,
        string? assignedTo,
        DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(organizationName);

        return new Request
        {
            Title = title.Trim(),
            OrganizationName = organizationName.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Priority = priority,
            AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim(),
            Status = RequestStatus.New,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        };
    }

    public void ChangeStatus(RequestStatus newStatus, string changedBy, DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (!StatusTransitions.IsAllowed(Status, newStatus))
        {
            throw new InvalidStatusTransitionException(Status, newStatus);
        }

        var previous = Status;
        Status = newStatus;
        UpdatedAt = utcNow;

        Raise(new RequestStatusChanged(Id, previous, newStatus, changedBy, utcNow));
    }
}
