using System.Net.Mail;
using CampusMarket.Domain.Common;

namespace CampusMarket.Domain.Members;

public sealed record Email
{
    public const int MaxLength = 254;

    public string Value { get; }

    private Email(string value) => Value = value;
    public static Result<Email> Create(string? value)
    {
        var text = value?.Trim() ?? string.Empty;

        if (text.Length == 0)
            return Error.Validation("Email is required.");
        if (text.Length > MaxLength)
            return Error.Validation($"Email must be at most {MaxLength} characters.");

        if (!MailAddress.TryCreate(text, out var parsed) || parsed.Address != text || !parsed.Host.Contains('.'))
            return Error.Validation("Email is not a valid address.");

        return new Email(text.ToLowerInvariant());
    }

    public override string ToString() => Value;
}
