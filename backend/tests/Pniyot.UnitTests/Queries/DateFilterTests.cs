using Pniyot.Application.Requests.Queries;

namespace Pniyot.UnitTests.Queries;

public sealed class DateFilterTests
{
    [Fact]
    public void A_local_time_from_model_binding_is_turned_back_into_utc()
    {
        var utc = new DateTime(2026, 12, 5, 22, 0, 0, DateTimeKind.Utc);

        var result = RequestQueryableExtensions.AsUtc(utc.ToLocalTime());

        Assert.Equal(utc, result);
        Assert.Equal(DateTimeKind.Utc, result.Kind);
    }

    [Fact]
    public void A_date_without_a_zone_is_treated_as_utc()
    {
        var unspecified = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Unspecified);

        var result = RequestQueryableExtensions.AsUtc(unspecified);

        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result);
    }
}
