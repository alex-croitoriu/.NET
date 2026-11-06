namespace CampusMarket.Features.Auth.Login;

public sealed record LoginCommand(string? Email, string? Password);
