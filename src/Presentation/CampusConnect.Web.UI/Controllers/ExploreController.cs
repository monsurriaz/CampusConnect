using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.Explore;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Route("explore")]
public sealed class ExploreController(
    CommunityFeedApiClient feedApi,
    StudentProfileApiClient profilesApi,
    MarketplaceApiClient marketplaceApi) : Controller
{
    [HttpGet("", Name = "ExploreIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var token = await TokenAsync();
        var feedTask = feedApi.BrowseAsync(token, null, "Latest", ct);
        var tutorsTask = profilesApi.SearchTutorsAsync(token, null, ct);
        var resourcesTask = marketplaceApi.BrowseResourcesAsync(token, null, null, ct);
        var marketTask = marketplaceApi.BrowseAsync(token, null, null, ct);
        await Task.WhenAll(feedTask, tutorsTask, resourcesTask, marketTask);
        ViewData["Title"] = "Explore campus";
        ViewData["PageClass"] = "public-explore-page";
        var errors = new List<string>();
        if (!feedTask.Result.Succeeded) errors.AddRange(feedTask.Result.Errors);
        if (!tutorsTask.Result.Succeeded) errors.AddRange(tutorsTask.Result.Errors);
        if (!resourcesTask.Result.Succeeded) errors.AddRange(resourcesTask.Result.Errors);
        if (!marketTask.Result.Succeeded) errors.AddRange(marketTask.Result.Errors);
        return View(new ExploreHomeViewModel(feedTask.Result.Value?.Take(3).ToArray() ?? [],
            tutorsTask.Result.Value?.Count ?? 0, resourcesTask.Result.Value?.Count ?? 0,
            marketTask.Result.Value?.Count ?? 0, errors.Count > 0 ? string.Join(" ", errors.Distinct()) : null));
    }

    [HttpGet("feed", Name = "ExploreFeed")]
    public async Task<IActionResult> Feed(CommunityPostKind? kind, string sort = "Latest", string? search = null, CancellationToken ct = default)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        if (sort is not ("Latest" or "LatestActivity" or "Relevant")) sort = "Latest";
        var result = await feedApi.BrowseAsync(await TokenAsync(), kind, sort, ct, search);
        ViewData["Title"] = "Campus feed";
        ViewData["PageClass"] = "public-explore-page";
        return View(new ExploreFeedViewModel(kind, sort, search, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("feed/{id:int}", Name = "ExplorePost")]
    public async Task<IActionResult> Post(int id, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await feedApi.GetAsync(await TokenAsync(), id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        ViewData["Title"] = result.Value.Post.Title;
        ViewData["PageClass"] = "public-explore-page";
        return View(new ExplorePostViewModel(result.Value, null));
    }

    [HttpGet("tutors", Name = "ExploreTutors")]
    public async Task<IActionResult> Tutors(string? search, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await profilesApi.SearchTutorsAsync(await TokenAsync(), search, ct);
        ViewData["Title"] = "Find a tutor";
        ViewData["PageClass"] = "public-explore-page";
        return View(new ExploreTutorViewModel(search, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("marketplace", Name = "ExploreMarketplace")]
    public async Task<IActionResult> Marketplace(string? search, MarketplaceCategory? category, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await marketplaceApi.BrowseAsync(await TokenAsync(), search, category, ct);
        ViewData["Title"] = "Marketplace";
        ViewData["PageClass"] = "public-explore-page";
        return View("Listings", new ExploreListingsViewModel(search, category, result.Value ?? [], false, result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("marketplace/{id:int}", Name = "ExploreListing")]
    public async Task<IActionResult> Listing(int id, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await marketplaceApi.GetAsync(await TokenAsync(), id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        ViewData["Title"] = result.Value.Title;
        ViewData["PageClass"] = "public-explore-page";
        return View("Listing", new ExploreListingViewModel(result.Value, false));
    }

    [HttpGet("borrow-rent", Name = "ExploreResources")]
    public async Task<IActionResult> Resources(string? search, MarketplaceCategory? category, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await marketplaceApi.BrowseResourcesAsync(await TokenAsync(), search, category, ct);
        ViewData["Title"] = "Borrow & rent";
        ViewData["PageClass"] = "public-explore-page";
        return View("Listings", new ExploreListingsViewModel(search, category, result.Value ?? [], true, result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("borrow-rent/{id:int}", Name = "ExploreResource")]
    public async Task<IActionResult> Resource(int id, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoute("DashboardIndex");
        var result = await marketplaceApi.GetResourceAsync(await TokenAsync(), id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        ViewData["Title"] = result.Value.Title;
        ViewData["PageClass"] = "public-explore-page";
        return View("Listing", new ExploreListingViewModel(result.Value, true));
    }

    private Task<string?> TokenAsync() => HttpContext.GetTokenAsync("access_token");
}
