namespace CampusConnect.Web.UI.Models.CommunityFeed;

public sealed record CommunityFeedMineViewModel(IReadOnlyList<CommunityPostApiItem> Posts, string? ErrorMessage);
