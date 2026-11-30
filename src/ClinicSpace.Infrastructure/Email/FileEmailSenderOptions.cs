namespace ClinicSpace.Infrastructure.Email;

/// <summary>Settings for <see cref="FileEmailSender"/>, bound from the <c>Email</c> configuration section.</summary>
public sealed class FileEmailSenderOptions
{
    public const string SectionName = "Email";

    /// <summary>Where <c>.eml</c> files are written. Relative paths are relative to the working directory.</summary>
    public string Directory { get; set; } = "dev-emails";

    /// <summary>The From address on every email.</summary>
    public string From { get; set; } = "no-reply@clinicspace.example";
}
