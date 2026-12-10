using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Web.UI.Models.Administration;

namespace CampusConnect.Web.UI.Services;

public sealed class CampusEventsApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<CampusEventApiItem>>> ListAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<CampusEventApiItem>>(HttpMethod.Get, "api/events", token, null, ct);
    public Task<ApiResult<IReadOnlyList<CampusEventApiItem>>> MineAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<CampusEventApiItem>>(HttpMethod.Get, "api/events/mine", token, null, ct);
    public Task<ApiResult<CampusEventApiItem>> GetAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<CampusEventApiItem>(HttpMethod.Get, $"api/events/{id}", token, null, ct);
    public Task<ApiResult<IReadOnlyList<CampusEventAttendeeApiItem>>> AttendeesAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<CampusEventAttendeeApiItem>>(HttpMethod.Get, $"api/events/{id}/registrations", token, null, ct);
    public Task<ApiResult<CampusEventApiItem>> SaveAsync(string token, int? id, CampusEventFormApiInput input, CancellationToken ct = default) =>
        SendAsync<CampusEventApiItem>(id.HasValue ? HttpMethod.Put : HttpMethod.Post, id.HasValue ? $"api/events/{id}" : "api/events", token, input, ct);
    public Task<ApiResult<CampusEventApiItem>> RegisterAsync(string token, int id, bool cancel, CancellationToken ct = default) =>
        SendAsync<CampusEventApiItem>(cancel ? HttpMethod.Delete : HttpMethod.Post, $"api/events/{id}/register", token, cancel ? null : new { }, ct);
    public Task<ApiResult<CampusEventActionApiItem>> DeleteAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<CampusEventActionApiItem>(HttpMethod.Delete, $"api/events/{id}", token, null, ct);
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
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent && typeof(T) == typeof(CampusEventActionApiItem)) return ApiResult<T>.Success((T)(object)new CampusEventActionApiItem(true));
                var value = await response.Content.ReadFromJsonAsync<T>(ct);
                return value is null ? ApiResult<T>.Failure("The service returned an empty response.") : ApiResult<T>.Success(value);
            }
            try
            {
                using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (document.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                    return ApiResult<T>.Failure(detail.GetString() ?? "The request could not be completed.");
            }
            catch (JsonException) { }
            return ApiResult<T>.Failure("We couldn't complete that request. Please try again.");
        }
        catch (HttpRequestException) { return ApiResult<T>.Failure("CampusConnect could not reach the API. Check that it is running and try again."); }
    }
}
