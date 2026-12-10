using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Models.Tutoring;

namespace CampusConnect.Web.UI.Services;

public sealed class StudentProfileApiClient(HttpClient httpClient)
{
    public Task<ApiResult<StudentProfileLookupApiResponse>> GetMineAsync(
        string token, CancellationToken cancellationToken = default) =>
        SendAsync<StudentProfileLookupApiResponse>(HttpMethod.Get, "api/profiles/me", token, null, cancellationToken);

    public Task<ApiResult<StudentProfileLookupApiResponse>> GetPublicAsync(
        string? token, string userId, CancellationToken cancellationToken = default) =>
        SendAsync<StudentProfileLookupApiResponse>(HttpMethod.Get, $"api/profiles/{Uri.EscapeDataString(userId)}", token, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<TutorOfferApiItem>>> SearchTutorsAsync(
        string? token, string? search, CancellationToken cancellationToken = default)
    {
        var path = "api/tutor-offers" + (string.IsNullOrWhiteSpace(search)
            ? string.Empty
            : "?search=" + Uri.EscapeDataString(search.Trim()));
        return SendAsync<IReadOnlyList<TutorOfferApiItem>>(HttpMethod.Get, path, token, null, cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<TutorOfferApiItem>>> GetPendingTutorsAsync(
        string token, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<TutorOfferApiItem>>(
            HttpMethod.Get, "api/tutor-offers/pending", token, null, cancellationToken);

    public Task<ApiResult<TutorOfferApiItem>> ReviewTutorAsync(
        string token, int offerId, TutorOfferReviewApiInput body,
        CancellationToken cancellationToken = default) =>
        SendAsync<TutorOfferApiItem>(HttpMethod.Post,
            $"api/tutor-offers/{offerId}/review", token, body, cancellationToken);

    public Task<ApiResult<IReadOnlyList<TutorOfferApiItem>>> GetMyTutorOffersAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<TutorOfferApiItem>>(HttpMethod.Get, "api/tutor-offers/mine", token, null, ct);
    public Task<ApiResult<TutorOfferApiItem>> GetTutorOfferAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<TutorOfferApiItem>(HttpMethod.Get, $"api/tutor-offers/{id}", token, null, ct);
    public Task<ApiResult<IReadOnlyList<TutorOfferApiItem>>> GetTutorOffersForStudentAsync(string token, string userId, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<TutorOfferApiItem>>(HttpMethod.Get, $"api/tutor-offers/users/{Uri.EscapeDataString(userId)}", token, null, ct);
    public Task<ApiResult<TutorOfferApiItem>> CreateTutorOfferAsync(string token, TutorOfferApiInput body, CancellationToken ct = default) =>
        SendAsync<TutorOfferApiItem>(HttpMethod.Post, "api/tutor-offers", token, body, ct);
    public Task<ApiResult<TutorOfferApiItem>> UpdateTutorOfferAsync(string token, int id, TutorOfferApiInput body, CancellationToken ct = default) =>
        SendAsync<TutorOfferApiItem>(HttpMethod.Put, $"api/tutor-offers/{id}", token, body, ct);
    public Task<ApiResult<TutorOfferApiItem>> SetTutorOfferActiveAsync(string token, int id, bool active, CancellationToken ct = default) =>
        SendAsync<TutorOfferApiItem>(HttpMethod.Patch, $"api/tutor-offers/{id}/active", token, new { Active = active }, ct);

    public Task<ApiResult<StudentProfileApiItem>> SaveMineAsync(
        string token, StudentProfileApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<StudentProfileApiItem>(HttpMethod.Put, "api/profiles/me", token, body, cancellationToken);

    public Task<ApiResult<TutorSessionApiItem>> CreateTutorSessionAsync(
        string token, int tutorOfferId, TutorSessionApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<TutorSessionApiItem>(HttpMethod.Post,
            $"api/tutoring-requests/offers/{tutorOfferId}", token, body, cancellationToken);

    public Task<ApiResult<IReadOnlyList<TutorSessionApiItem>>> GetMyTutorSessionsAsync(
        string token, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<TutorSessionApiItem>>(HttpMethod.Get, "api/tutoring-requests/mine", token, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<TutorSessionApiItem>>> GetTutorSessionInboxAsync(
        string token, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<TutorSessionApiItem>>(HttpMethod.Get, "api/tutoring-requests/inbox", token, null, cancellationToken);

    public Task<ApiResult<IReadOnlyList<DateTimeOffset>>> GetUnavailableTutorSlotsAsync(string token, int tutorOfferId, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<DateTimeOffset>>(HttpMethod.Get, $"api/tutoring-requests/offers/{tutorOfferId}/unavailable-slots", token, null, cancellationToken);

    public Task<ApiResult<TutorSessionApiItem>> RespondTutorSessionAsync(
        string token, int id, TutorSessionDecisionApiInput body, CancellationToken cancellationToken = default) =>
        SendAsync<TutorSessionApiItem>(HttpMethod.Post, $"api/tutoring-requests/{id}/respond", token, body, cancellationToken);

    public Task<ApiResult<TutorSessionApiItem>> CompleteTutorSessionAsync(
        string token, int id, CancellationToken cancellationToken = default) =>
        SendAsync<TutorSessionApiItem>(HttpMethod.Post, $"api/tutoring-requests/{id}/complete", token, new { }, cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method, string path, string? token, object? body, CancellationToken cancellationToken)
        where T : class
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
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
            _ => "We couldn't complete that request. Please try again."
        };
    }
}
