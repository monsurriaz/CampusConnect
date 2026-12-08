using CampusConnect.Entities.Enums;
using Microsoft.AspNetCore.Authentication;

namespace CampusConnect.Web.UI.Services;

public sealed class StudentVerificationStatusService(StudentVerificationApiClient api)
{
    public async Task<bool> IsApprovedAsync(HttpContext context, CancellationToken ct = default)
    {
        if (context.Items.TryGetValue("StudentVerificationApproved", out var cached) && cached is bool value) return value;
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return false;
        var result = await api.GetMineAsync(token, ct);
        var approved = result.Succeeded && result.Value?.Any(item => item.Status == StudentVerificationStatus.Approved) == true;
        context.Items["StudentVerificationApproved"] = approved;
        return approved;
    }
}
