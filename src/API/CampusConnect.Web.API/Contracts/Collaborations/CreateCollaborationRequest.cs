using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.API.Contracts.Collaborations;

public sealed class CreateCollaborationRequest
{
    [EnumDataType(typeof(CollaborationKind))]
    public CollaborationKind Kind { get; init; }

    [Required, StringLength(120, MinimumLength = 4)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    public string Topic { get; init; } = string.Empty;

    [Required, StringLength(3000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [StringLength(500)]
    public string? RequiredSkills { get; init; }

    [StringLength(300)]
    public string? Schedule { get; init; }

    [Range(2, 50)]
    public int MaximumMembers { get; init; } = 5;
}
