using ClinicSpace.Domain.Requests;
using ClinicSpace.Infrastructure.Email;

namespace ClinicSpace.Infrastructure.Tests.Email;

public sealed class EmailTemplateBuilderTests
{
    private static readonly DecisionEmailModel Model = new()
    {
        RequestId = 42,
        RequesterName = "Riley Green",
        RequesterEmail = "riley.green@example.nhs.uk",
        RegionName = "North",
        SiteName = "York",
        BuildingName = "Elm House",
        // December, so UK time is UTC.
        Start = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero),
        End = new DateTimeOffset(2026, 12, 8, 12, 30, 0, TimeSpan.Zero),
        Outcome = RequestStatus.Accepted,
    };

    [Fact]
    public void BuildDecision_Accepted_HasAcceptedSubject()
    {
        var email = EmailTemplateBuilder.BuildDecision(Model);

        Assert.Equal("Your clinic space request #42 has been accepted", email.Subject);
    }

    [Fact]
    public void BuildDecision_Rejected_HasRejectedSubject()
    {
        var email = EmailTemplateBuilder.BuildDecision(Model with { Outcome = RequestStatus.Rejected });

        Assert.Equal("Your clinic space request #42 has been rejected", email.Subject);
    }

    [Fact]
    public void BuildDecision_IsAddressedToTheRequester()
    {
        var email = EmailTemplateBuilder.BuildDecision(Model);

        Assert.Equal("riley.green@example.nhs.uk", email.To);
        Assert.StartsWith("Dear Riley Green,", email.Body);
    }

    [Theory]
    [InlineData(RequestStatus.Accepted, "accepted")]
    [InlineData(RequestStatus.Rejected, "rejected")]
    public void BuildDecision_BodyHasReferenceLocationDatesAndOutcome(RequestStatus outcome, string outcomeText)
    {
        var email = EmailTemplateBuilder.BuildDecision(Model with { Outcome = outcome });

        Assert.Contains($"request #42 has been {outcomeText}", email.Body);
        Assert.Contains("Elm House, York, North", email.Body);
        Assert.Contains("Tuesday 8 December 2026, 10:00 to 12:30", email.Body);
    }

    [Fact]
    public void BuildDecision_ShowsTimesInUkTime()
    {
        // British Summer Time is UTC+1.
        var summer = Model with
        {
            Start = new DateTimeOffset(2027, 6, 15, 9, 0, 0, TimeSpan.Zero),
            End = new DateTimeOffset(2027, 6, 15, 11, 0, 0, TimeSpan.Zero),
        };

        var email = EmailTemplateBuilder.BuildDecision(summer);

        Assert.Contains("Tuesday 15 June 2027, 10:00 to 12:00", email.Body);
    }

    [Fact]
    public void BuildDecision_SpanningDays_ShowsBothDates()
    {
        var overnight = Model with
        {
            Start = new DateTimeOffset(2026, 12, 8, 20, 0, 0, TimeSpan.Zero),
            End = new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero),
        };

        var email = EmailTemplateBuilder.BuildDecision(overnight);

        Assert.Contains("Tuesday 8 December 2026, 20:00 to Wednesday 9 December 2026, 08:00", email.Body);
    }

    [Theory]
    [InlineData(RequestStatus.Submitted)]
    [InlineData((RequestStatus)99)]
    public void BuildDecision_NotADecision_Throws(RequestStatus outcome)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EmailTemplateBuilder.BuildDecision(Model with { Outcome = outcome }));
    }
}
