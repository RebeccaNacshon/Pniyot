namespace Pniyot.Infrastructure.Search;

public enum SearchMode
{
    Like,

    FullText,
}

public sealed class SearchOptions
{
    public const string SectionName = "Search";

    public SearchMode Mode { get; init; } = SearchMode.FullText;
}
