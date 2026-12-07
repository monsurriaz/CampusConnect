using System.Net.Http.Json;
using System.Text.Json;

namespace CampusConnect.Web.UI.Services;

public sealed class AuthenticationApiClient(HttpClient httpClient)
{
    public Task<AuthenticationApiResult> RegisterAsync(string email, string password, string firstName, string lastName) =>
        SendAsync("api/auth/register", email, password, firstName, lastName);

    public Task<AuthenticationApiResult> LoginAsync(string email, string password) =>
        SendAsync("api/auth/login", email, password, null, null);

    private async Task<AuthenticationApiResult> SendAsync(
        string endpoint,
        string email,
        string password,
        string? firstName,
        string? lastName)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                endpoint,
                new AuthenticationRequest(email, password, firstName, lastName));

            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<AuthenticationApiResponse>();
                return payload is null
                    ? AuthenticationApiResult.Failure("The authentication service returned an empty response.")
                    : AuthenticationApiResult.Success(payload);
            }

            return AuthenticationApiResult.Failure(
                await ReadErrorsAsync(response, endpoint.EndsWith("login", StringComparison.Ordinal)));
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

        return ["We couldn't complete that request. Please try again."];
    }
}

public sealed record AuthenticationRequest(string Email, string Password, string? FirstName, string? LastName);

public sealed record AuthenticationApiResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string UserId,
    string Email,
    IReadOnlyList<string> Roles);

public sealed record AuthenticationApiResult(
    AuthenticationApiResponse? Response,
    IReadOnlyList<string> Errors)
{
    public bool Succeeded => Response is not null;

    public static AuthenticationApiResult Success(AuthenticationApiResponse response) =>
        new(response, []);

    public static AuthenticationApiResult Failure(string error) =>
        new(null, [error]);

    public static AuthenticationApiResult Failure(IReadOnlyList<string> errors) =>
        new(null, errors);
}
