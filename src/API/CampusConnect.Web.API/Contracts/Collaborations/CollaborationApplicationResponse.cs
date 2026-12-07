namespace CampusConnect.Web.API.Contracts.Collaborations;

public sealed record CollaborationApplicationResponse(
    int Id,
    int OpportunityId,
    string ApplicantUserId,
    string ApplicantName,
    string Message,
    string Status,
    string? DecisionNote,
    DateTime AppliedAt,
    DateTime? RespondedAt);
