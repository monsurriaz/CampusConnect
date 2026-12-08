using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusConnect.Web.UI.Models.Reviews;

namespace CampusConnect.Web.UI.Services;

public sealed class ReviewsApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<StudentReviewApiItem>>> MineAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<StudentReviewApiItem>>(HttpMethod.Get, "api/reviews/mine", token, null, ct);
    public Task<ApiResult<IReadOnlyList<StudentReviewApiItem>>> ForUserAsync(string token, string userId, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<StudentReviewApiItem>>(HttpMethod.Get, $"api/reviews/users/{Uri.EscapeDataString(userId)}", token, null, ct);
    public Task<ApiResult<StudentReviewApiItem>> MarketplaceAsync(string token, int purchaseId, CreateReviewApiInput body, CancellationToken ct = default) =>
        SendAsync<StudentReviewApiItem>(HttpMethod.Post, $"api/reviews/marketplace/{purchaseId}", token, body, ct);
    public Task<ApiResult<StudentReviewApiItem>> TutoringAsync(string token, int sessionId, CreateReviewApiInput body, CancellationToken ct = default) =>
        SendAsync<StudentReviewApiItem>(HttpMethod.Post, $"api/reviews/tutoring/{sessionId}", token, body, ct);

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
