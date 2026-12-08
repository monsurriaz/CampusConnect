using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Tutoring;

public sealed class RespondTutorSessionRequest
{
    public bool Accept { get; init; }

    [StringLength(1000)]
    public string? DecisionNote { get; init; }
}
