using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Web.UI.Models.Messaging;

namespace CampusConnect.Web.UI.Services;

public sealed class MessagingApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<ConversationApiItem>>> ListAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ConversationApiItem>>(HttpMethod.Get, "api/messages", token, null, ct);
    public Task<ApiResult<UnreadMessageCountApiItem>> UnreadCountAsync(string token, CancellationToken ct = default) =>
        SendAsync<UnreadMessageCountApiItem>(HttpMethod.Get, "api/messages/unread-count", token, null, ct);
    public Task<ApiResult<ConversationDetailsApiItem>> GetAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<ConversationDetailsApiItem>(HttpMethod.Get, $"api/messages/{id}", token, null, ct);
    public Task<ApiResult<ConversationApiItem>> StartAsync(string token, StartConversationApiInput body, CancellationToken ct = default) =>
        SendAsync<ConversationApiItem>(HttpMethod.Post, "api/messages/start", token, body, ct);
    public Task<ApiResult<ConversationApiItem>> OpenServiceConversationAsync(string token, string contextType, int contextId, CancellationToken ct = default) =>
        SendAsync<ConversationApiItem>(HttpMethod.Post, "api/messages/service-conversations", token, new { ContextType = contextType, ContextId = contextId }, ct);
    public Task<ApiResult<ConversationApiItem>> SendAsync(string token, int id, SendMessageApiInput body, CancellationToken ct = default) =>
        SendAsync<ConversationApiItem>(HttpMethod.Post, $"api/messages/{id}/send", token, body, ct);
    public Task<ApiResult<MessageReadApiItem>> MarkReadAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<MessageReadApiItem>(HttpMethod.Post, $"api/messages/{id}/read", token, new { }, ct);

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
            return ApiResult<T>.Failure(await ReadErrorAsync(response, ct));
        }
        catch (HttpRequestException) { return ApiResult<T>.Failure("CampusConnect could not reach the API. Check that it is running and try again."); }
    }

    internal static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (document.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString() ?? "The request could not be completed.";
        }
        catch (JsonException) { }
        return (int)response.StatusCode switch
        {
            401 => "Your sign-in has expired. Please sign in again.",
            403 => "Approved student verification is required for this action.",
            404 => "This conversation could not be found.",
            >= 500 and <= 599 => $"The API returned a server error ({(int)response.StatusCode}). Check the API terminal for details.",
            _ => "We couldn't complete that request. Please try again."
        };
    }
}
