using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Resources;

public sealed class RespondResourceRequest
{
    public bool Accept { get; init; }

    [MaxLength(1000)]
    public string? DecisionNote { get; init; }
}
