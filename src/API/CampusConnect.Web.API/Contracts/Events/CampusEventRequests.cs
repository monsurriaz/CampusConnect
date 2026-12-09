using System.ComponentModel.DataAnnotations;

namespace CampusConnect.Web.API.Contracts.Events;

public sealed record SaveCampusEventRequest(
    [Required, StringLength(160)] string Title,
    [Required, StringLength(4000, MinimumLength = 10)] string Description,
    [StringLength(200)] string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    [Range(1, 100000)] int? Capacity,
    bool IsPublished);
public sealed record CampusEventResponse(int Id, string Title, string Description, string? Location, DateTime StartsAt,
    DateTime? EndsAt, int? Capacity, bool IsPublished, string OrganizerName, int RegisteredCount, bool IsRegistered);
