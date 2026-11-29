namespace ClinicSpace.Domain.Common;

/// <summary>
/// Outcome of an operation that can fail validation. On failure, <see cref="Errors"/> maps each
/// field name to its messages, the same shape as <c>ValidationProblemDetails.Errors</c>.
/// </summary>
public sealed class Result<T>
{
    private Result(T? value, IReadOnlyDictionary<string, string[]> errors)
    {
        Value = value;
        Errors = errors;
    }

    public T? Value { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool Succeeded => Errors.Count == 0;

    public static Result<T> Success(T value) => new(value, new Dictionary<string, string[]>());

    public static Result<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        errors.Count == 0
            ? throw new ArgumentException("An invalid result needs at least one error.", nameof(errors))
            : new(default, errors);
}
