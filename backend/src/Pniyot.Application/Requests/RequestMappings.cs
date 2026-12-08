using System.Linq.Expressions;
using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests;

public static class RequestMappings
{
    public static readonly Expression<Func<Request, RequestDto>> ToDtoExpression = r => new RequestDto(
        r.Id, r.Title, r.OrganizationName, r.Status, r.Priority, r.AssignedTo, r.CreatedAt, r.UpdatedAt, r.Version);

    public static readonly Expression<Func<Request, RequestDetailsDto>> ToDetailsDtoExpression = r => new RequestDetailsDto(
        r.Id, r.Title, r.OrganizationName, r.Description, r.Status, r.Priority, r.AssignedTo, r.CreatedAt, r.UpdatedAt, r.Version);

    private static readonly Func<Request, RequestDto> Compiled = ToDtoExpression.Compile();

    public static RequestDto ToDto(this Request request) => Compiled(request);

    public static readonly Expression<Func<RequestStatusChange, StatusChangeDto>> ToStatusChangeDto = c => new StatusChangeDto(
        c.Id, c.PreviousStatus, c.NewStatus, c.ChangedAt, c.ChangedBy);
}
