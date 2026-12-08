using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.Queries;

public interface IRequestSearch
{
    IQueryable<Request> Apply(IQueryable<Request> requests, string term);
}
