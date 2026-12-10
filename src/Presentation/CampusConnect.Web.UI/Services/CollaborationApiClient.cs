using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.Collaborations;

namespace CampusConnect.Web.UI.Services;

public sealed class CollaborationApiClient(HttpClient httpClient)
{
    public Task<ApiResult<IReadOnlyList<CollaborationApiItem>>> BrowseAsync(
        string token, string? search, CollaborationKind? kind, CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add("search=" + Uri.EscapeDataString(search.Trim()));
        if (kind.HasValue) query.Add("kind=" + kind.Value);
        return SendAsync<IReadOnlyList<CollaborationApiItem>>(HttpMethod.Get,
            "api/collaborations" + (query.Count == 0 ? string.Empty : "?" + string.Join("&", query)), token, null, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<CollaborationApiItem>>> GetMineAsync(
        string token, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<CollaborationApiItem>>(HttpMethod.Get, "api/collaborations/mine", token, null, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> GetAsync(
        string token, int id, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Get, $"api/collaborations/{id}", token, null, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> CreateAsync(
        string token, CollaborationCreateApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Post, "api/collaborations", token, body, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> UpdateAsync(
        string token, int id, CollaborationCreateApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Put, $"api/collaborations/{id}", token, body, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> ApplyAsync(
        string token, int id, CollaborationApplyApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Post, $"api/collaborations/{id}/applications", token, body, cancellationToken);

    public Task<ApiResult<IReadOnlyList<CollaborationApplicationApiItem>>> GetApplicationsAsync(
        string token, int id, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<CollaborationApplicationApiItem>>(HttpMethod.Get,
            $"api/collaborations/{id}/applications", token, null, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> DecideAsync(
        string token, int applicationId, CollaborationDecisionApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Post,
            $"api/collaborations/applications/{applicationId}/decision", token, body, cancellationToken);

    public Task<ApiResult<CollaborationApiItem>> CloseAsync(
        string token, int id, CancellationToken cancellationToken = default) =>
        SendAsync<CollaborationApiItem>(HttpMethod.Post, $"api/collaborations/{id}/close", token, new { }, cancellationToken);

    public Task<ApiResult<IReadOnlyList<CollaborationChatMessageApiItem>>> GetMessagesAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<CollaborationChatMessageApiItem>>(HttpMethod.Get, $"api/collaborations/{id}/messages", token, null, ct);

    public Task<ApiResult<CollaborationChatMessageApiItem>> SendMessageAsync(string token, int id, CollaborationChatMessageApiInput body, CancellationToken ct = default) =>
        SendAsync<CollaborationChatMessageApiItem>(HttpMethod.Post, $"api/collaborations/{id}/messages", token, body, ct);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method, string path, string token, object? body, CancellationToken cancellationToken)
        where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null ? ApiResult<T>.Failure("The service returned an empty response.") : ApiResult<T>.Success(value);
            }
            return ApiResult<T>.Failure(await ReadErrorAsync(response, cancellationToken));
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Failure("CampusConnect could not reach the API. Check that it is running and try again.");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString() ?? "The request could not be completed.";
        }
        catch (JsonException) { }
        return (int)response.StatusCode switch
        {
            401 => "Your sign-in has expired. Please sign in again.",
            403 => "This action is only available to verified students with the required access.",
            404 => "The collaboration could not be found.",
            >= 500 and <= 599 => $"The API returned a server error ({(int)response.StatusCode}). Check the API terminal for details.",
            _ => "We couldn't complete that request. Please try again."
        };
    }
}
