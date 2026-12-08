using System.ComponentModel.DataAnnotations;
using CampusConnect.Entities.Enums;

namespace CampusConnect.Web.UI.Models.Tutoring;

public sealed record TutorOfferApiItem(int Id, string UserId, string TutorName, string? Program, string? Department,
    string? ProfileImageUrl, string Subject, string Introduction, decimal? HourlyRate, string? Availability,
    string Status, bool IsActive, string? ReviewNotes, DateTime? ReviewedAt, DateTime CreatedAt);
public sealed record TutorOfferApiInput(string Subject, string Introduction, decimal? HourlyRate, string? Availability);
public sealed record TutorOfferReviewApiInput(bool Approve, string? ReviewNotes);

public sealed class TutorOfferFormViewModel
{
    public int? Id { get; set; }
    [Required, StringLength(120, MinimumLength = 2)] public string Subject { get; set; } = string.Empty;
    [Required, StringLength(1000, MinimumLength = 10)] public string Introduction { get; set; } = string.Empty;
    [Range(typeof(decimal), "0", "999999.99")] [Display(Name = "Hourly rate (BDT); leave blank for free tutoring")] public decimal? HourlyRate { get; set; }
    public List<TutorWeeklySlotFormItem> WeeklySlots { get; set; } = Enum.GetValues<DayOfWeek>()
        .Select(day => new TutorWeeklySlotFormItem { Day = day }).ToList();

    public string ToAvailability() => string.Join(";", WeeklySlots.Where(x => x.Enabled && !string.IsNullOrWhiteSpace(x.Time))
        .OrderBy(x => x.Day).Select(x => $"{x.Day.ToString()[..3]}={x.Time}+06:00"));
}

public sealed class TutorWeeklySlotFormItem
{
    public DayOfWeek Day { get; set; }
    public bool Enabled { get; set; }
    public string? Time { get; set; }
}

public sealed class TutorOffersPageViewModel
{
    public IReadOnlyList<TutorOfferApiItem> Offers { get; init; } = [];
    public bool IsVerified { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed record TutorSessionPageViewModel(TutorOfferApiItem Offer, TutorSessionRequestFormViewModel Form, IReadOnlyList<DateTimeOffset> AvailableSlots);

