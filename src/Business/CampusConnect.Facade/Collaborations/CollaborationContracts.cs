using CampusConnect.Entities.Enums;

namespace CampusConnect.Facade.Collaborations;

public sealed record CreateCollaborationInput(
    CollaborationKind Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers);

public sealed record UpdateCollaborationInput(
    CollaborationKind Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers);

public sealed record CollaborationItem(
    int Id,
    string CreatorUserId,
    string CreatorName,
    CollaborationKind Kind,
    string Title,
    string Topic,
    string Description,
    string? RequiredSkills,
    string? Schedule,
    int MaximumMembers,
    int MemberCount,
    CollaborationStatus Status,
    CollaborationApplicationStatus? MyApplicationStatus,
    DateTime CreatedAt);

public sealed record CollaborationApplicationItem(
    int Id,
    int OpportunityId,
    string ApplicantUserId,
    string ApplicantName,
    string Message,
    CollaborationApplicationStatus Status,
    string? DecisionNote,
    DateTime AppliedAt,
    DateTime? RespondedAt);

public sealed record CollaborationOperationResult(
    CollaborationItem? Item,
    string? Error,
    bool NotFound = false,
    bool Forbidden = false)
{
    public bool Succeeded => Item is not null;
}

public sealed record CollaborationApplicationsResult(
    IReadOnlyList<CollaborationApplicationItem> Applications,
    string? Error = null,
    bool NotFound = false,
    bool Forbidden = false);

public interface ICollaborationService
{
    Task<IReadOnlyList<CollaborationItem>> BrowseAsync(string? search, CollaborationKind? kind, string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CollaborationItem>> GetMineAsync(string userId, CancellationToken cancellationToken = default);
    Task<CollaborationItem?> GetAsync(int id, string userId, CancellationToken cancellationToken = default);
    Task<CollaborationOperationResult> CreateAsync(string userId, CreateCollaborationInput input, CancellationToken cancellationToken = default);
    Task<CollaborationOperationResult> UpdateAsync(int opportunityId, string ownerUserId, UpdateCollaborationInput input, CancellationToken cancellationToken = default);
    Task<CollaborationOperationResult> ApplyAsync(int opportunityId, string userId, string message, CancellationToken cancellationToken = default);
    Task<CollaborationApplicationsResult> GetApplicationsAsync(int opportunityId, string ownerUserId, CancellationToken cancellationToken = default);
    Task<CollaborationOperationResult> DecideAsync(int applicationId, string ownerUserId, bool accept, string? decisionNote, CancellationToken cancellationToken = default);
    Task<CollaborationOperationResult> CloseAsync(int opportunityId, string ownerUserId, CancellationToken cancellationToken = default);
}
