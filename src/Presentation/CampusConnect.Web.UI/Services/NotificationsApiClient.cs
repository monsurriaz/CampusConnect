using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusConnect.Web.UI.Models.Notifications;

namespace CampusConnect.Web.UI.Services;

public sealed class NotificationsApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<NotificationApiItem>>> ListAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<NotificationApiItem>>(HttpMethod.Get, "api/notifications", token, null, ct);
    public Task<ApiResult<UnreadNotificationCountApiItem>> UnreadCountAsync(string token, CancellationToken ct = default) =>
        SendAsync<UnreadNotificationCountApiItem>(HttpMethod.Get, "api/notifications/unread-count", token, null, ct);
    public Task<ApiResult<NotificationReadApiItem>> MarkReadAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<NotificationReadApiItem>(HttpMethod.Post, $"api/notifications/{id}/read", token, new { }, ct);
    public Task<ApiResult<NotificationReadApiItem>> MarkAllReadAsync(string token, CancellationToken ct = default) =>
        SendAsync<NotificationReadApiItem>(HttpMethod.Post, "api/notifications/read-all", token, new { }, ct);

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
