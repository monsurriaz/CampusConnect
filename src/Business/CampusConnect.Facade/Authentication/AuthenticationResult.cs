namespace CampusConnect.Facade.Authentication;

public sealed record AuthenticationResult(
    AuthenticationResponse? Response,
    IReadOnlyList<string> Errors)
{
    public bool Succeeded => Response is not null;

    public static AuthenticationResult Success(AuthenticationResponse response) =>
        new(response, []);

    public static AuthenticationResult Failure(IEnumerable<string> errors) =>
        new(null, errors.ToArray());
}
