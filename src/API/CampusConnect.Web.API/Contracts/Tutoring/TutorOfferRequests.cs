using System.ComponentModel.DataAnnotations;
namespace CampusConnect.Web.API.Contracts.Tutoring;
public sealed record TutorOfferRequest([Required, StringLength(120, MinimumLength = 1)] string Subject,
    [Required, StringLength(1000, MinimumLength = 1)] string Introduction,
    [Range(typeof(decimal), "0", "999999.99")] decimal? HourlyRate,
    [StringLength(300)] string? Availability);
public sealed record TutorOfferActiveRequest(bool Active);
public sealed record TutorOfferReviewRequest(bool Approve, string? ReviewNotes);
public sealed record TutorOfferResponse(int Id, string UserId, string TutorName, string? Program, string? Department,
    string? ProfileImageUrl, string Subject, string Introduction, decimal? HourlyRate, string? Availability,
    string Status, bool IsActive, string? ReviewNotes, DateTime? ReviewedAt, DateTime CreatedAt);
