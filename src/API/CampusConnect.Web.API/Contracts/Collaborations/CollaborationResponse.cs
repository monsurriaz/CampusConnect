namespace CampusConnect.Web.API.Contracts.Collaborations;

public sealed record CollaborationResponse(
    int Id,
    string CreatorUserId,
    string CreatorName,
    string Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers,
    int MemberCount,
    string Status,
    string? MyApplicationStatus,
    DateTime CreatedAt);
