using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Reviews;

public sealed record CreateReviewRequest([Range(1, 5)] int Rating, [StringLength(2000)] string? Comment);
public sealed record StudentReviewResponse(int Id, string Kind, int ContextId, string ReviewerUserId, string ReviewerName,
    string ReviewedUserId, string ReviewedUserName, int Rating, string? Comment, DateTime CreatedAt);
