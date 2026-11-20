using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Members;

public sealed record Password
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public string Value { get; }

    private Password(string value) => Value = value;

    public static Result<Password> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Error.Validation("Password is required.");
        if (value.Length < MinLength)
            return Error.Validation($"Password must be at least {MinLength} characters.");
        if (value.Length > MaxLength)
            return Error.Validation($"Password must be at most {MaxLength} characters.");

        return new Password(value);
    }

    public override string ToString() => "***";
}
