using Pniyot.Infrastructure.Search;

namespace Pniyot.UnitTests.Queries;

public sealed class FullTextSearchConditionTests
{
    [Theory]
    [InlineData("perm", "\"perm*\"")]
    [InlineData("  work   perm ", "\"work*\" AND \"perm*\"")]
    [InlineData("Acme-Ltd", "\"AcmeLtd*\"")]
    public void Words_become_prefix_terms_joined_with_AND(string input, string expected) =>
        Assert.Equal(expected, FullTextRequestSearch.ToSearchCondition(input));

    [Theory]
    [InlineData("\" OR \"x")]
    [InlineData("a*\") OR NEAR((b,c))")]
    [InlineData("'; DROP TABLE Requests;--")]
    public void Syntax_characters_never_reach_the_condition(string input)
    {
        var condition = FullTextRequestSearch.ToSearchCondition(input)!;

        var stripped = condition.Replace("\"", "", StringComparison.Ordinal).Replace("*", "", StringComparison.Ordinal)
            .Replace(" AND ", "", StringComparison.Ordinal);
        Assert.All(stripped, c => Assert.True(char.IsLetterOrDigit(c), $"unexpected '{c}' in {condition}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("!!! ---")]
    public void Input_without_letters_or_digits_produces_no_condition(string input) =>
        Assert.Null(FullTextRequestSearch.ToSearchCondition(input));
}
