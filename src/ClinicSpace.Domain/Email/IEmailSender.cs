namespace ClinicSpace.Domain.Email;

/// <summary>Sends notification emails.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
