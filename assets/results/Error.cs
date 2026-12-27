namespace Application.Common.Results;

public sealed record Error
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);

    public Error(string code, string description, ErrorType type, TimeSpan? retryAfter = null)
    {
        if (type == ErrorType.RateLimited && (retryAfter is not { } delay || delay <= TimeSpan.Zero))
        {
            throw new ArgumentOutOfRangeException(nameof(retryAfter), "A rate-limit error requires a positive retry delay.");
        }

        Code = code;
        Description = description;
        Type = type;
        RetryAfter = retryAfter;
    }

    public string Code { get; }
    public string Description { get; }
    public ErrorType Type { get; }
    public TimeSpan? RetryAfter { get; }

    public static Error Failure(string code, string description) => new(code, description, ErrorType.Failure);
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);
    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);
    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);
    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
    public static Error RateLimited(string code, string description, TimeSpan retryAfter) =>
        new(code, description, ErrorType.RateLimited, retryAfter);
}
