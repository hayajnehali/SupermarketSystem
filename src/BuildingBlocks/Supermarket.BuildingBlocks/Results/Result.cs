namespace Supermarket.BuildingBlocks.Results;

/// <summary>
/// نتيجة عملية لا تعيد بيانات: نجاح، أو فشل متوقع بخطأ واحد على الأقل.
/// </summary>
public class Result
{
    private static readonly Result Succeeded = new([]);

    protected Result(IReadOnlyList<Error> errors) => Errors = errors;

    public bool IsSuccess => Errors.Count == 0;

    /// <summary>Empty on success.</summary>
    public IReadOnlyList<Error> Errors { get; }

    public static Result Success() => Succeeded;

    public static Result Failure(params IReadOnlyList<Error> errors) => new(RequireErrors(errors));

    protected static IReadOnlyList<Error> RequireErrors(IReadOnlyList<Error> errors)
        => errors.Count > 0 ? errors : throw new ArgumentException("A failure needs at least one error.", nameof(errors));
}

/// <summary>
/// نتيجة عملية تعيد بيانات عند النجاح.
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _data;

    private Result(T? data, IReadOnlyList<Error> errors) : base(errors) => _data = data;

    /// <summary>The data of a successful result; reading it from a failure is a programming error.</summary>
    public T Data => IsSuccess ? _data! : throw new InvalidOperationException("A failed result has no data.");

    public static Result<T> Success(T data) => new(data, []);

    public static new Result<T> Failure(params IReadOnlyList<Error> errors) => new(default, RequireErrors(errors));
}
