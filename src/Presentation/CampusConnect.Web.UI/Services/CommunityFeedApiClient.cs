using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.CommunityFeed;

namespace CampusConnect.Web.UI.Services;

public sealed class CommunityFeedApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<CommunityPostApiItem>>> BrowseAsync(string? token, CommunityPostKind? kind, string sort, CancellationToken ct = default, string? search = null) =>
        SendAsync<IReadOnlyList<CommunityPostApiItem>>(HttpMethod.Get, "api/community-feed?" + (kind.HasValue ? $"kind={kind}&" : "") + $"sort={Uri.EscapeDataString(sort)}" + (string.IsNullOrWhiteSpace(search) ? "" : "&search=" + Uri.EscapeDataString(search)), token, null, ct);
    public Task<ApiResult<IReadOnlyList<CommunityPostApiItem>>> MineAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<CommunityPostApiItem>>(HttpMethod.Get, "api/community-feed/mine", token, null, ct);
    public Task<ApiResult<CommunityPostDetailsApiItem>> GetAsync(string? token, int id, CancellationToken ct = default) =>
        SendAsync<CommunityPostDetailsApiItem>(HttpMethod.Get, $"api/community-feed/posts/{id}", token, null, ct);
    public Task<ApiResult<CommunityPostApiItem>> CreateAsync(string token, CommunityPostApiInput body, CancellationToken ct = default) =>
        SendAsync<CommunityPostApiItem>(HttpMethod.Post, "api/community-feed/posts", token, body, ct);
    public Task<ApiResult<CommunityReplyApiItem>> ReplyAsync(string token, int id, CommunityReplyApiInput body, CancellationToken ct = default) =>
        SendAsync<CommunityReplyApiItem>(HttpMethod.Post, $"api/community-feed/posts/{id}/replies", token, body, ct);
    public Task<ApiResult<CommunityPostApiItem>> ResolveAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<CommunityPostApiItem>(HttpMethod.Post, $"api/community-feed/posts/{id}/resolve", token, new { }, ct);
    public Task<ApiResult<CommunityReportApiItem>> ReportAsync(string token, int id, CommunityReportApiInput body, CancellationToken ct = default) =>
        SendAsync<CommunityReportApiItem>(HttpMethod.Post, $"api/community-feed/posts/{id}/report", token, body, ct);
    public Task<ApiResult<CommunityReportApiItem>> AppealAsync(string token, int id, CommunityReportApiInput body, CancellationToken ct = default) =>
        SendAsync<CommunityReportApiItem>(HttpMethod.Post, $"api/community-feed/posts/{id}/appeal", token, body, ct);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, string? token, object? body, CancellationToken ct) where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(ct);
                return value is null ? ApiResult<T>.Failure("The service returned an empty response.") : ApiResult<T>.Success(value);
            }
            var error = "We couldn't complete that request. Please try again.";
            try
            {
                using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (document.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String) error = detail.GetString() ?? error;
            }
            catch (JsonException) { }
            return ApiResult<T>.Failure(error);
        }
        catch (HttpRequestException) { return ApiResult<T>.Failure("CampusConnect could not reach the API. Check that it is running and try again."); }
    }
}
