using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Services;

public sealed class StudentVerificationApiClient(HttpClient httpClient)
{
    public Task<ApiResult<IReadOnlyList<StudentVerificationApiItem>>> GetMineAsync(
        string accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<StudentVerificationApiItem>>(
            HttpMethod.Get,
            "api/student-verifications/mine",
            accessToken,
            body: null,
            cancellationToken);

    public Task<ApiResult<StudentVerificationApiItem>> SubmitAsync(
        string accessToken,
        SubmitStudentVerificationApiRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<StudentVerificationApiItem>(
            HttpMethod.Post,
            "api/student-verifications",
            accessToken,
            request,
            cancellationToken);

    public Task<ApiResult<IReadOnlyList<PendingStudentVerificationApiItem>>> GetPendingAsync(
        string accessToken,
        CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<PendingStudentVerificationApiItem>>(
            HttpMethod.Get,
            "api/student-verifications/pending",
            accessToken,
            body: null,
            cancellationToken);

    public Task<ApiResult<StudentVerificationApiItem>> ReviewAsync(
        string accessToken,
        int verificationId,
        ReviewStudentVerificationApiRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<StudentVerificationApiItem>(
            HttpMethod.Post,
            $"api/student-verifications/{verificationId}/review",
            accessToken,
            request,
            cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string endpoint,
        string accessToken,
        object? body,
        CancellationToken cancellationToken)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return ApiResult<T>.Failure("Your sign-in has expired. Please sign in again.");
        }

        try
        {
            using var request = new HttpRequestMessage(method, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null
                    ? ApiResult<T>.Failure("The service returned an empty response.")
                    : ApiResult<T>.Success(value);
            }

            return ApiResult<T>.Failure(await ReadErrorsAsync(response, cancellationToken));
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Failure(
                "CampusConnect could not reach the API. Make sure the API is running and try again.");
        }
    }

    private static async Task<IReadOnlyList<string>> ReadErrorsAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            var errors = new List<string>();

            if (root.TryGetProperty("errors", out var groups)
                && groups.ValueKind == JsonValueKind.Object)
            {
                foreach (var group in groups.EnumerateObject())
                {
                    if (group.Value.ValueKind == JsonValueKind.Array)
                    {
                        errors.AddRange(group.Value.EnumerateArray()
                            .Where(item => item.ValueKind == JsonValueKind.String)
                            .Select(item => item.GetString()!)
                            .Where(item => !string.IsNullOrWhiteSpace(item)));
                    }
                }
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            if (root.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(detail.GetString()))
            {
                return [detail.GetString()!];
            }
        }
        catch (JsonException)
        {
            // Fall through to a safe, generic message for non-JSON API responses.
        }

        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => ["Your sign-in has expired. Please sign in again."],
            System.Net.HttpStatusCode.Forbidden => ["Your account does not have access to this action."],
            _ => ["We couldn't complete that request. Please try again."]
        };
    }
}

public sealed record StudentVerificationApiItem(
    int Id,
    string StudentIdNumber,
    string? UniversityEmail,
    StudentVerificationStatus Status,
    DateTime SubmittedAt,
    DateTime? ReviewedAt,
    string? ReviewNotes);

public sealed record PendingStudentVerificationApiItem(
    int Id,
    string UserId,
    string? Email,
    string StudentIdNumber,
    string? UniversityEmail,
    DateTime SubmittedAt);

public sealed record SubmitStudentVerificationApiRequest(
    string StudentIdNumber,
    string? UniversityEmail);

public sealed record ReviewStudentVerificationApiRequest(
    bool Approve,
    string? ReviewNotes);

public sealed record ApiResult<T>(T? Value, IReadOnlyList<string> Errors)
    where T : class
{
    public bool Succeeded => Value is not null;

    public static ApiResult<T> Success(T value) => new(value, []);

    public static ApiResult<T> Failure(string error) => new(null, [error]);

    public static ApiResult<T> Failure(IReadOnlyList<string> errors) => new(null, errors);
}
