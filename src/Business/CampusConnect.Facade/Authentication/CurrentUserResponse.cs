namespace CampusConnect.Facade.Authentication;

public sealed record CurrentUserResponse(
    string UserId,
    string Email,
    IReadOnlyList<string> Roles);
