using Pniyot.Application.Requests.Queries;
using Pniyot.Domain.Requests;

namespace Pniyot.Infrastructure.Search;

public sealed class LikeRequestSearch : IRequestSearch
{
    public IQueryable<Request> Apply(IQueryable<Request> requests, string term) =>
        requests.Where(r => r.Title.Contains(term) || r.OrganizationName.Contains(term));
}
