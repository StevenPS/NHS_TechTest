using ClinicSpace.Domain.Email;
using ClinicSpace.Infrastructure.Email;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Infrastructure.Tests.Email;

public sealed class FileEmailSenderTests : IDisposable
{
    private const string From = "no-reply@clinicspace.example";

    private static readonly EmailMessage Message = new(
        "riley.green@example.nhs.uk",
        "Your clinic space request #42 has been accepted",
        "Dear Riley Green,\r\n\r\nYour request has been accepted.\r\n");

    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), $"clinicspace-emails-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task SendAsync_WritesOneEmlFile_CreatingTheDirectory()
    {
        await SendAsync(Message);

        var file = Assert.Single(Directory.GetFiles(_directory));
        Assert.Equal(".eml", Path.GetExtension(file));
    }

    [Fact]
    public async Task SendAsync_EmlHasTheMessageHeaders()
    {
        await SendAsync(Message);

        var (headers, _) = ReadEml();
        Assert.Equal(From, headers["From"]);
        Assert.Equal(Message.To, headers["To"]);
        Assert.Equal(Message.Subject, headers["Subject"]);
        Assert.Equal("1.0", headers["MIME-Version"]);
        Assert.StartsWith("text/plain", headers["Content-Type"]);
        // RFC 5322 date-time, e.g. "Tue, 08 Dec 2026 10:00:00 +0000".
        Assert.Matches(@"^([A-Z][a-z]{2}, )?\d{1,2} [A-Z][a-z]{2} \d{4} \d{2}:\d{2}(:\d{2})? [+-]\d{4}", headers["Date"]);
    }

    [Fact]
    public async Task SendAsync_EmlHasTheBodyAfterABlankLine()
    {
        await SendAsync(Message);

        var (_, body) = ReadEml();
        Assert.Contains("Your request has been accepted.", body);
    }

    [Fact]
    public async Task SendAsync_TwoEmails_WritesTwoFiles()
    {
        await SendAsync(Message);
        await SendAsync(Message with { Subject = "Your clinic space request #43 has been rejected" });

        Assert.Equal(2, Directory.GetFiles(_directory, "*.eml").Length);
    }

    private Task SendAsync(EmailMessage message) =>
        new FileEmailSender(
                Options.Create(new FileEmailSenderOptions { Directory = _directory, From = From }),
                NullLogger<FileEmailSender>.Instance)
            .SendAsync(message, TestContext.Current.CancellationToken);

    /// <summary>
    /// Splits the single .eml file into headers and body as RFC 5322 defines them: CRLF line endings,
    /// headers (possibly folded onto indented continuation lines) up to the first empty line, then the body.
    /// </summary>
    private (IReadOnlyDictionary<string, string> Headers, string Body) ReadEml()
    {
        var text = File.ReadAllText(Assert.Single(Directory.GetFiles(_directory, "*.eml")));
        var separator = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        Assert.True(separator > 0, "The .eml has no blank line between the headers and the body.");

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? last = null;
        foreach (var line in text[..separator].Split("\r\n"))
        {
            if (line.Length > 0 && char.IsWhiteSpace(line[0]) && last is not null)
            {
                headers[last] += " " + line.Trim();
                continue;
            }

            var colon = line.IndexOf(':');
            Assert.True(colon > 0, $"\"{line}\" is not a header line.");
            last = line[..colon];
            headers[last] = line[(colon + 1)..].Trim();
        }

        return (headers, text[(separator + 4)..]);
    }
}
