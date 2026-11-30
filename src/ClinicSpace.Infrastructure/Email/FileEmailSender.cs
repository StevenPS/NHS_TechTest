using System.Globalization;
using System.Text;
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
    ILogger<FileEmailSender> logger,
    TimeProvider? timeProvider = null) : IEmailSender
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var now = _time.GetUtcNow();
        var id = Guid.NewGuid().ToString("N");

        var eml = new StringBuilder()
            .Append("From: ").Append(HeaderValue(settings.From)).Append("\r\n")
            .Append("To: ").Append(HeaderValue(message.To)).Append("\r\n")
            .Append("Subject: ").Append(EncodeIfNeeded(HeaderValue(message.Subject))).Append("\r\n")
            .Append("Date: ").Append(now.ToString("ddd, dd MMM yyyy HH:mm:ss '+0000'", CultureInfo.InvariantCulture)).Append("\r\n")
            .Append("Message-ID: <").Append(id).Append("@clinicspace.local>\r\n")
            .Append("MIME-Version: 1.0\r\n")
            .Append("Content-Type: text/plain; charset=utf-8\r\n")
            .Append("Content-Transfer-Encoding: 8bit\r\n")
            .Append("\r\n")
            .Append(message.Body.ReplaceLineEndings("\r\n"))
            .ToString();

        var directory = Path.GetFullPath(settings.Directory);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{now:yyyyMMdd-HHmmss}-{id}.eml");

        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        await using (var writer = new StreamWriter(file, Utf8NoBom))
        {
            await writer.WriteAsync(eml.AsMemory(), cancellationToken);
        }

        logger.LogInformation("Email \"{Subject}\" to {To} written to {Path}", message.Subject, message.To, path);
    }

    /// <summary>A line break in a header value would let it add headers of its own.</summary>
    private static string HeaderValue(string value) =>
        value.AsSpan().ContainsAny('\r', '\n')
            ? throw new ArgumentException("Email header values cannot contain line breaks.", nameof(value))
            : value;

    /// <summary>Non-ASCII text in a header must be RFC 2047 encoded.</summary>
    private static string EncodeIfNeeded(string value) =>
        Ascii.IsValid(value) ? value : $"=?utf-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(value))}?=";
}
