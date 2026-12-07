namespace CampusConnect.Facade.Authentication;

public interface IAuthenticationService
{
    Task<AuthenticationResult> RegisterAsync(
        string email,
        string password,
        string? firstName = null,
        string? lastName = null,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<CurrentUserResponse?> GetCurrentUserAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
