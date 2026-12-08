using Pniyot.Domain.Common;

namespace Pniyot.Domain.Requests;

public sealed class InvalidStatusTransitionException(RequestStatus from, RequestStatus to)
    : DomainException($"אי אפשר להעביר פנייה מהסטטוס \"{from.ToHebrew()}\" לסטטוס \"{to.ToHebrew()}\".")
{
    public RequestStatus From { get; } = from;
    public RequestStatus To { get; } = to;
}
