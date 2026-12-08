using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusConnect.Web.UI.Models.Connections;

namespace CampusConnect.Web.UI.Services;

public sealed class StudentConnectionsApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<StudentConnectionApiItem>>> SearchAsync(string token, string q, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<StudentConnectionApiItem>>(HttpMethod.Get, $"api/connections/search?q={Uri.EscapeDataString(q)}", token, null, ct);
    public Task<ApiResult<IReadOnlyList<StudentConnectionApiItem>>> IncomingAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<StudentConnectionApiItem>>(HttpMethod.Get, "api/connections/incoming", token, null, ct);
    public Task<ApiResult<IReadOnlyList<StudentConnectionApiItem>>> MineAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<StudentConnectionApiItem>>(HttpMethod.Get, "api/connections", token, null, ct);
    public Task<ApiResult<StudentConnectionMutationApiItem>> SendRequestAsync(string token, string userId, CancellationToken ct = default) =>
        SendAsync<StudentConnectionMutationApiItem>(HttpMethod.Post, $"api/connections/{Uri.EscapeDataString(userId)}", token, new { }, ct);
    public Task<ApiResult<StudentConnectionMutationApiItem>> RespondAsync(string token, int requestId, bool accept, CancellationToken ct = default) =>
        SendAsync<StudentConnectionMutationApiItem>(HttpMethod.Post, $"api/connections/{requestId}/respond", token, new { accept }, ct);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, string token, object? body, CancellationToken ct) where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(ct);
                return value is null ? ApiResult<T>.Failure("The service returned an empty response.") : ApiResult<T>.Success(value);
            }
            return ApiResult<T>.Failure(await MessagingApiClient.ReadErrorAsync(response, ct));
        }
        catch (HttpRequestException) { return ApiResult<T>.Failure("CampusConnect could not reach the API. Check that it is running and try again."); }
    }
}
