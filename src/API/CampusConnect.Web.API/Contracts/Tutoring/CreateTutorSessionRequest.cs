using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Tutoring;

public sealed class CreateTutorSessionRequest
{
    [Required, StringLength(120, MinimumLength = 1)]
    public string Subject { get; init; } = string.Empty;

    public DateTimeOffset RequestedFor { get; init; }

    [StringLength(1000)]
    public string? Message { get; init; }
}
