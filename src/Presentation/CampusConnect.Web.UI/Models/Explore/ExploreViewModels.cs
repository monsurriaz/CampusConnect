using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.CommunityFeed;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Tutoring;

namespace CampusConnect.Web.UI.Models.Explore;

public sealed record ExploreHomeViewModel(IReadOnlyList<CommunityPostApiItem> Posts, int TutorCount, int ResourceCount, int MarketplaceCount, string? ErrorMessage);
public sealed record ExploreFeedViewModel(CommunityPostKind? Kind, string Sort, string? Search, IReadOnlyList<CommunityPostApiItem> Posts, string? ErrorMessage);
public sealed record ExplorePostViewModel(CommunityPostDetailsApiItem Details, string? ErrorMessage);
public sealed record ExploreTutorViewModel(string? Search, IReadOnlyList<TutorOfferApiItem> Tutors, string? ErrorMessage);
public sealed record ExploreListingsViewModel(string? Search, MarketplaceCategory? Category, IReadOnlyList<MarketplaceApiListing> Listings, bool IsResource, string? ErrorMessage);
public sealed record ExploreListingViewModel(MarketplaceApiListing Listing, bool IsResource);
