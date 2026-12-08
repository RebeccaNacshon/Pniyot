using System.Text;
using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Requests.Queries;
using Pniyot.Domain.Requests;

namespace Pniyot.Infrastructure.Search;

public sealed class FullTextRequestSearch : IRequestSearch
{
    public IQueryable<Request> Apply(IQueryable<Request> requests, string term)
    {
        var condition = ToSearchCondition(term);
        if (condition is null)
        {
            return requests.Where(_ => false);
        }

        return requests.Where(r =>
            EF.Functions.Contains(r.Title, condition) || EF.Functions.Contains(r.OrganizationName, condition));
    }

    public static string? ToSearchCondition(string term)
    {
        var words = term
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => new string(word.Where(char.IsLetterOrDigit).ToArray()))
            .Where(word => word.Length > 0)
            .Take(8)
            .ToList();

        if (words.Count == 0)
        {
            return null;
        }

        var condition = new StringBuilder();
        foreach (var word in words)
        {
            if (condition.Length > 0)
            {
                condition.Append(" AND ");
            }

            condition.Append('"').Append(word).Append("*\"");
        }

        return condition.ToString();
    }
}
