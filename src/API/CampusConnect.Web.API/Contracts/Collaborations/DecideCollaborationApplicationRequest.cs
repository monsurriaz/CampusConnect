using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Collaborations;

public sealed class DecideCollaborationApplicationRequest
{
    public bool Accept { get; init; }

    [StringLength(1000)]
    public string? DecisionNote { get; init; }
}
