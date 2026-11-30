using System.Globalization;
using ClinicSpace.Domain.Email;
using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>
/// Builds the plain-text emails the application sends. Dates and times are shown in UK time
/// (Europe/London), since that is where the clinics are.
/// </summary>
public static class EmailTemplateBuilder
{
    private const string DateTimeFormat = "dddd d MMMM yyyy, HH:mm";

    private static readonly CultureInfo UkCulture = CultureInfo.GetCultureInfo("en-GB");
    private static readonly TimeZoneInfo UkTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    /// <summary>Tells the requester their request was accepted or rejected.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The outcome is not Accepted or Rejected.</exception>
    public static EmailMessage BuildDecision(DecisionEmailModel model)
    {
        var (outcome, nextStep) = model.Outcome switch
        {
            RequestStatus.Accepted => ("accepted", "The space is booked for you at the time above."),
            RequestStatus.Rejected => ("rejected", "If you still need clinic space, please submit a new request."),
            _ => throw new ArgumentOutOfRangeException(
                nameof(model), model.Outcome, "A decision email needs an Accepted or Rejected outcome."),
        };

        var body = string.Join("\n",
            $"Dear {model.RequesterName},",
            "",
            $"Your clinic space request #{model.RequestId} has been {outcome}.",
            "",
            $"Location: {model.BuildingName}, {model.SiteName}, {model.RegionName}",
            $"When: {FormatRange(model.Start, model.End)}",
            "",
            nextStep,
            "",
            "This is an automated message from MPFT Clinic Space. Please do not reply.",
            "");

        return new EmailMessage(
            model.RequesterEmail,
            $"Your clinic space request #{model.RequestId} has been {outcome}",
            body);
    }

    /// <summary>"Tuesday 8 December 2026, 10:00 to 12:30", with the end date repeated only when it differs.</summary>
    private static string FormatRange(DateTimeOffset start, DateTimeOffset end)
    {
        var localStart = TimeZoneInfo.ConvertTime(start, UkTime);
        var localEnd = TimeZoneInfo.ConvertTime(end, UkTime);

        var endText = localStart.Date == localEnd.Date
            ? localEnd.ToString("HH:mm", UkCulture)
            : localEnd.ToString(DateTimeFormat, UkCulture);

        return $"{localStart.ToString(DateTimeFormat, UkCulture)} to {endText}";
    }
}
