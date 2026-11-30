using ClinicSpace.Domain.Email;

namespace ClinicSpace.Infrastructure.Tests.TestSupport;

/// <summary>Records emails instead of sending them. Set <see cref="FailWith"/> to make sending throw.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _sent = [];

    public IReadOnlyList<EmailMessage> Sent => _sent;

    public Exception? FailWith { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        _sent.Add(message);
        return Task.CompletedTask;
    }
}
