using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Web.UI.Models.Administration;

namespace CampusConnect.Web.UI.Services;

public sealed class AdministrationApiClient(HttpClient http)
{
    public Task<ApiResult<IReadOnlyList<AdminUserApiItem>>> UsersAsync(string token, string? search, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<AdminUserApiItem>>(HttpMethod.Get, "api/admin/users" + (string.IsNullOrWhiteSpace(search) ? "" : "?search=" + Uri.EscapeDataString(search)), token, null, ct);
    public Task<ApiResult<AdminActionApiItem>> SetAdminAsync(string token, string id, bool value, CancellationToken ct = default) =>
        SendAsync<AdminActionApiItem>(HttpMethod.Post, $"api/admin/users/{Uri.EscapeDataString(id)}/admin-role", token, new AdminActionApiInput(value), ct);
    public Task<ApiResult<AdminActionApiItem>> SetStaffRoleAsync(string token, string id, string role, bool value, CancellationToken ct = default) =>
        SendAsync<AdminActionApiItem>(HttpMethod.Post, $"api/admin/users/{Uri.EscapeDataString(id)}/staff-role", token, new { Role = role, Value = value }, ct);
    public Task<ApiResult<AdminActionApiItem>> SetResponsibilitiesAsync(string token, string id, IReadOnlyList<string> permissions, CancellationToken ct = default) =>
        SendAsync<AdminActionApiItem>(HttpMethod.Put, $"api/admin/users/{Uri.EscapeDataString(id)}/responsibilities", token, new AdminUserResponsibilitiesApiInput(permissions), ct);
    public Task<ApiResult<AdminActionApiItem>> SuspendAsync(string token, string id, bool value, CancellationToken ct = default) =>
        SendAsync<AdminActionApiItem>(HttpMethod.Post, $"api/admin/users/{Uri.EscapeDataString(id)}/suspension", token, new AdminActionApiInput(value), ct);
    public Task<ApiResult<IReadOnlyList<AdminReportApiItem>>> ReportsAsync(string token, string? status, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<AdminReportApiItem>>(HttpMethod.Get, "api/admin/reports" + (string.IsNullOrWhiteSpace(status) ? "" : "?status=" + Uri.EscapeDataString(status)), token, null, ct);
    public Task<ApiResult<AdminReportApiItem>> ReviewReportAsync(string token, int id, AdminReportReviewApiInput input, CancellationToken ct = default) =>
        SendAsync<AdminReportApiItem>(HttpMethod.Post, $"api/admin/reports/{id}/review", token, input, ct);
    public Task<ApiResult<IReadOnlyList<ServiceConversationReviewApiItem>>> ServiceConversationsAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ServiceConversationReviewApiItem>>(HttpMethod.Get, "api/admin/service-conversations", token, null, ct);
    public Task<ApiResult<ServiceConversationReviewApiResult>> ReadServiceConversationAsync(string token, int id, ServiceConversationReviewApiInput input, CancellationToken ct = default) =>
        SendAsync<ServiceConversationReviewApiResult>(HttpMethod.Post, $"api/admin/service-conversations/{id}/read", token, input, ct);
    public Task<ApiResult<IReadOnlyList<ServiceConversationAuditApiItem>>> ServiceConversationAuditAsync(string token, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ServiceConversationAuditApiItem>>(HttpMethod.Get, "api/admin/service-conversations/audit", token, null, ct);
    public Task<ApiResult<IReadOnlyList<ServiceConversationAuditApiItem>>> ServiceConversationAuditForAsync(string token, int id, CancellationToken ct = default) =>
        SendAsync<IReadOnlyList<ServiceConversationAuditApiItem>>(HttpMethod.Get, $"api/admin/service-conversations/{id}/audit", token, null, ct);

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
                if (response.StatusCode == System.Net.HttpStatusCode.NoContent && typeof(T) == typeof(AdminActionApiItem)) return ApiResult<T>.Success((T)(object)new AdminActionApiItem(true));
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
