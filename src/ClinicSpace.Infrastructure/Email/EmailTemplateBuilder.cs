using ClinicSpace.Domain.Email;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>
/// Builds the plain-text emails the application sends. Dates and times are shown in UK time
/// (Europe/London), since that is where the clinics are.
/// </summary>
public static class EmailTemplateBuilder
{
    // TODO (Step 6, green): subject and body for an accepted or rejected request.
    public static EmailMessage BuildDecision(DecisionEmailModel model)
    {
        _ = model;
        throw new NotImplementedException();
    }
}
