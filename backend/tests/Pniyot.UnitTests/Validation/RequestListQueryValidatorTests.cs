using Pniyot.Application.Requests.Queries;
using Pniyot.Domain.Requests;

namespace Pniyot.UnitTests.Validation;

public sealed class RequestListQueryValidatorTests
{
    private readonly RequestListQueryValidator _validator = new();

    [Fact]
    public void Defaults_are_valid() => Assert.True(_validator.Validate(new RequestListQuery()).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(RequestListQueryValidator.MaxPageSize + 1)]
    public void Page_size_outside_1_to_100_is_rejected(int pageSize)
    {
        var result = _validator.Validate(new RequestListQuery { PageSize = pageSize });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RequestListQuery.PageSize));
    }

    [Fact]
    public void Date_range_must_not_be_reversed()
    {
        var result = _validator.Validate(new RequestListQuery
        {
            CreatedFrom = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedTo = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RequestListQuery.CreatedTo));
    }

    [Fact]
    public void Undefined_enum_values_are_rejected()
    {
        var result = _validator.Validate(new RequestListQuery { Status = [(RequestStatus)9] });

        Assert.False(result.IsValid);
    }
}
