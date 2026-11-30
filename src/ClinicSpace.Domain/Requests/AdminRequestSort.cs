namespace ClinicSpace.Domain.Requests;

/// <summary>
/// The orders an administrator's request list can be sorted in, as passed in <c>?sort=</c>.
/// A leading <c>-</c> sorts descending.
/// </summary>
public static class AdminRequestSort
{
    /// <summary>Oldest submitted first.</summary>
    public const string SubmittedAscending = "submitted";

    /// <summary>Newest submitted first. The default.</summary>
    public const string SubmittedDescending = "-submitted";

    /// <summary>Earliest start first.</summary>
    public const string StartAscending = "start";

    /// <summary>Latest start first.</summary>
    public const string StartDescending = "-start";

    public const string Default = SubmittedDescending;

    public static IReadOnlyList<string> All { get; } =
        [SubmittedDescending, SubmittedAscending, StartAscending, StartDescending];
}
