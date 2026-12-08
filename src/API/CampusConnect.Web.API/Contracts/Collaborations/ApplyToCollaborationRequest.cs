using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Collaborations;

public sealed class ApplyToCollaborationRequest
{
    [Required, StringLength(1000, MinimumLength = 10)]
    public string Message { get; init; } = string.Empty;
}
