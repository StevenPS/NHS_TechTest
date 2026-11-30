using ClinicSpace.Domain.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Infrastructure.Email;

/// <summary>
/// Writes each email as an <c>.eml</c> file (openable in any mail client) instead of sending it,
/// and logs the file's path. There is deliberately no SMTP sender; see the README trade-offs.
/// </summary>
public sealed class FileEmailSender(
    IOptions<FileEmailSenderOptions> options,
    ILogger<FileEmailSender> logger) : IEmailSender
{
    // TODO (Step 6, green): write a valid .eml file to options.Directory and log its path.
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _ = (options, logger, message);
        throw new NotImplementedException();
    }
}
