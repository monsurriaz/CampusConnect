using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Net;
using System.Text.Json;

namespace CampusConnect.Web.UI.Services;

public sealed class AuthenticationApiClient(HttpClient httpClient)
{
    public Task<AuthenticationApiResult> RegisterAsync(string email, string password, string firstName, string lastName) =>
        SendAsync("api/auth/register", new AuthenticationRequest(email, password, firstName, lastName));

    public Task<AuthenticationApiResult> LoginAsync(string email, string password, bool rememberMe) =>
        SendAsync("api/auth/login", new AuthenticationRequest(email, password, RememberMe: rememberMe), isLogin: true);

    public Task<AuthenticationApiResult> RefreshAsync(string refreshToken) =>
        SendAsync("api/auth/refresh", new RefreshAuthenticationRequest(refreshToken));

    public async Task<ApiResult<CurrentUserAccessApiResponse>> CurrentUserAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var response = await httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode) return ApiResult<CurrentUserAccessApiResponse>.Failure("The current account could not be refreshed.");
            var value = await response.Content.ReadFromJsonAsync<CurrentUserAccessApiResponse>();
            return value is null ? ApiResult<CurrentUserAccessApiResponse>.Failure("The current account response was empty.")
                : ApiResult<CurrentUserAccessApiResponse>.Success(value);
        }
        catch (HttpRequestException)
        {
            return ApiResult<CurrentUserAccessApiResponse>.Failure("CampusConnect could not reach the API.");
        }
        catch (TaskCanceledException)
        {
            return ApiResult<CurrentUserAccessApiResponse>.Failure("The API request timed out.");
        }
    }

    public async Task RevokeAsync(string refreshToken)
    {
        try { using var response = await httpClient.PostAsJsonAsync("api/auth/logout", new RefreshAuthenticationRequest(refreshToken)); }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
    }

    private async Task<AuthenticationApiResult> SendAsync(string endpoint, object requestBody, bool isLogin = false)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(endpoint, requestBody);

            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<AuthenticationApiResponse>();
                return payload is null
                    ? AuthenticationApiResult.Failure("The authentication service returned an empty response.")
                    : AuthenticationApiResult.Success(payload);
            }

            return AuthenticationApiResult.Failure(
                await ReadErrorsAsync(response, isLogin), response.StatusCode);
        }
        catch (TaskCanceledException)
        {
            return AuthenticationApiResult.Failure(
                "The API request timed out after 100 seconds. If you are debugging, resume the API; otherwise check that SQL Server is running and reachable.");
        }
        catch (HttpRequestException)
        {
            return AuthenticationApiResult.Failure(
                "CampusConnect could not reach the API. Make sure the API is running and try again.");
        }
    }

    private static async Task<IReadOnlyList<string>> ReadErrorsAsync(
        HttpResponseMessage response,
        bool isLogin)
    {
        if (isLogin && response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return ["That email and password combination was not recognized."];
        }

        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);
            var root = document.RootElement;
            var errors = new List<string>();

            if (root.TryGetProperty("errors", out var errorGroups)
                && errorGroups.ValueKind == JsonValueKind.Object)
            {
                foreach (var group in errorGroups.EnumerateObject())
                {
                    if (group.Value.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    errors.AddRange(group.Value.EnumerateArray()
                        .Where(value => value.ValueKind == JsonValueKind.String)
                        .Select(value => value.GetString()!)
                        .Where(value => !string.IsNullOrWhiteSpace(value)));
                }
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            if (root.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(detail.GetString()))
            {
                return [detail.GetString()!];
            }
        }
        catch (JsonException)
        {
            // Use a generic message for non-JSON API responses.
        }

        return (int)response.StatusCode switch
        {
            404 => ["The API registration endpoint returned 404. Check that the API is running the current build."],
            >= 500 and <= 599 => [$"The API returned a server error ({(int)response.StatusCode}). Check the API terminal for the exception details."],
            var statusCode => [$"The API returned an unexpected response ({statusCode}). Please try again."]
        };
    }
}

public sealed record AuthenticationRequest(string Email, string Password, string? FirstName = null, string? LastName = null, bool RememberMe = false);
public sealed record RefreshAuthenticationRequest(string RefreshToken);

public sealed record AuthenticationApiResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record CurrentUserAccessApiResponse(string UserId, string Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);

public sealed record AuthenticationApiResult(
    AuthenticationApiResponse? Response,
    IReadOnlyList<string> Errors,
    HttpStatusCode? StatusCode = null)
{
    public bool Succeeded => Response is not null;

    public static AuthenticationApiResult Success(AuthenticationApiResponse response) =>
        new(response, [], HttpStatusCode.OK);

    public static AuthenticationApiResult Failure(string error, HttpStatusCode? statusCode = null) =>
        new(null, [error], statusCode);

    public static AuthenticationApiResult Failure(IReadOnlyList<string> errors, HttpStatusCode? statusCode = null) =>
        new(null, errors, statusCode);
}
