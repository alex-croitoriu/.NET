namespace CampusMarket.Domain.Common;

internal static class Guard
{
    public static Result<string> NotBlank(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Error.Validation($"{name} is required.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            return Error.Validation($"{name} must be at most {maxLength} characters.");

        return trimmed;
    }

    public static Result<string> OptionalText(string? value, string name, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length > maxLength)
            return Error.Validation($"{name} must be at most {maxLength} characters.");

        return trimmed;
    }

    public static Result<T> DefinedEnum<T>(T value, string name) where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
            return Error.Validation($"{name} has an invalid value.");

        return value;
    }

    public static Result<Guid> NotEmpty(Guid value, string name)
    {
        if (value == Guid.Empty)
            return Error.Validation($"{name} cannot be an empty GUID.");

        return value;
    }
}
