using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Resources;

namespace CampusConnect.Web.UI.Services;

public sealed class MarketplaceApiClient(HttpClient httpClient)
{
    public Task<ApiResult<IReadOnlyList<MarketplaceApiListing>>> BrowseAsync(
        string? accessToken, string? search, MarketplaceCategory? category,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (category.HasValue)
            query.Add($"category={category.Value}");
        var path = "api/marketplace" + (query.Count == 0 ? string.Empty : "?" + string.Join("&", query));
        return SendAsync<IReadOnlyList<MarketplaceApiListing>>(
            HttpMethod.Get, path, accessToken, null, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<MarketplaceApiListing>>> BrowseResourcesAsync(
        string? accessToken, string? search, MarketplaceCategory? category,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (category.HasValue) query.Add($"category={category.Value}");
        var path = "api/resources" + (query.Count == 0 ? string.Empty : "?" + string.Join("&", query));
        return SendAsync<IReadOnlyList<MarketplaceApiListing>>(
            HttpMethod.Get, path, accessToken, null, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<MarketplaceApiListing>>> GetMineAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<MarketplaceApiListing>>(
            HttpMethod.Get, "api/marketplace/mine", accessToken, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<MarketplaceApiListing>>> GetPendingReviewAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<MarketplaceApiListing>>(
            HttpMethod.Get, "api/marketplace/pending-review", accessToken, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<MarketplaceApiListing>>> GetMyResourcesAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<MarketplaceApiListing>>(
            HttpMethod.Get, "api/resources/mine", accessToken, null, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> GetResourceAsync(
        string? accessToken, int id, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
            HttpMethod.Get, $"api/resources/{id}", accessToken, null, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> CreateResourceAsync(
        string accessToken, MarketplaceApiRequest body, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(HttpMethod.Post, "api/resources", accessToken, body, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> UpdateResourceAsync(
        string accessToken, int id, MarketplaceApiRequest body, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(HttpMethod.Put, $"api/resources/{id}", accessToken, body, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> GetAsync(
        string? accessToken, int id, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
            HttpMethod.Get, $"api/marketplace/{id}", accessToken, null, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> CreateAsync(
        string accessToken, MarketplaceApiRequest body, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
        HttpMethod.Post, "api/marketplace", accessToken, body, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> UpdateAsync(
        string accessToken, int id, MarketplaceApiRequest body, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
            HttpMethod.Put, $"api/marketplace/{id}", accessToken, body, cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> SetStatusAsync(
        string accessToken, int id, MarketplaceListingStatus status, CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
            HttpMethod.Patch, $"api/marketplace/{id}/status", accessToken,
            new MarketplaceApiStatusRequest(status), cancellationToken);

    public Task<ApiResult<MarketplaceApiListing>> ReviewAsync(
        string accessToken, int id, MarketplaceApiReviewRequest body,
        CancellationToken cancellationToken = default) =>
        SendAsync<MarketplaceApiListing>(
            HttpMethod.Post, $"api/marketplace/{id}/review", accessToken, body, cancellationToken);

    public Task<ApiResult<IReadOnlyList<ResourceRequestApiItem>>> GetMyResourceRequestsAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<ResourceRequestApiItem>>(
            HttpMethod.Get, "api/resource-requests/mine", accessToken, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<ResourceRequestApiItem>>> GetResourceRequestInboxAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<ResourceRequestApiItem>>(
            HttpMethod.Get, "api/resource-requests/inbox", accessToken, null, cancellationToken);

    public Task<ApiResult<ResourceRequestApiItem>> CreateResourceRequestAsync(
        string accessToken, ResourceRequestApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<ResourceRequestApiItem>(HttpMethod.Post, "api/resource-requests", accessToken, body, cancellationToken);

    public Task<ApiResult<ResourceRequestApiItem>> RespondResourceRequestAsync(
        string accessToken, int id, ResourceRequestDecisionApiInput body,
        CancellationToken cancellationToken = default) =>
        SendAsync<ResourceRequestApiItem>(HttpMethod.Post, $"api/resource-requests/{id}/respond", accessToken, body, cancellationToken);

    public Task<ApiResult<ResourceRequestApiItem>> CompleteResourceRequestAsync(
        string accessToken, int id, CancellationToken cancellationToken = default) =>
        SendAsync<ResourceRequestApiItem>(HttpMethod.Post, $"api/resource-requests/{id}/complete", accessToken, new { }, cancellationToken);

    public Task<ApiResult<IReadOnlyList<MarketplacePurchaseApiItem>>> GetPurchasesAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<MarketplacePurchaseApiItem>>(HttpMethod.Get, "api/marketplace-purchases/mine", token, null, ct);
    public Task<ApiResult<IReadOnlyList<MarketplacePurchaseApiItem>>> GetPurchaseInboxAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<MarketplacePurchaseApiItem>>(HttpMethod.Get, "api/marketplace-purchases/inbox", token, null, ct);
    public Task<ApiResult<MarketplacePurchaseApiItem>> GetPurchaseAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<MarketplacePurchaseApiItem>(HttpMethod.Get, $"api/marketplace-purchases/{id}", token, null, ct);
    public Task<ApiResult<MarketplacePurchaseApiItem>> CreatePurchaseAsync(string token, int listingId, MarketplacePurchaseApiInput body, CancellationToken ct = default) =>
        SendAsync<MarketplacePurchaseApiItem>(HttpMethod.Post, $"api/marketplace-purchases/{listingId}", token, body, ct);
    public Task<ApiResult<MarketplacePurchaseApiItem>> RespondPurchaseAsync(string token, int id, bool accept, CancellationToken ct = default) =>
        SendAsync<MarketplacePurchaseApiItem>(HttpMethod.Post, $"api/marketplace-purchases/{id}/respond", token, new { Accept = accept }, ct);
    public Task<ApiResult<MarketplacePurchaseApiItem>> MarkPurchaseDeliveredAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<MarketplacePurchaseApiItem>(HttpMethod.Post, $"api/marketplace-purchases/{id}/delivered", token, new { }, ct);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method, string path, string? accessToken, object? body,
        CancellationToken cancellationToken) where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(accessToken)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null) request.Content = JsonContent.Create(body);
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null ? ApiResult<T>.Failure("The service returned an empty response.")
                    : ApiResult<T>.Success(value);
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
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString() ?? "The request could not be completed.";
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                return string.Join(" ", errors.EnumerateObject().SelectMany(item => item.Value.EnumerateArray())
                    .Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()));
        }
        catch (JsonException) { }

        return (int)response.StatusCode switch
        {
            401 => "Your sign-in has expired. Please sign in again.",
            403 => "This action is not available for your account.",
            404 => "The API route was not found (404). The API may be running an older build; restart the API and try again.",
            >= 500 and <= 599 => $"The API returned a server error ({(int)response.StatusCode}). Check the API terminal for the exception details.",
            var statusCode => $"The API returned an unexpected response ({statusCode}). Please try again."
        };
    }
}
