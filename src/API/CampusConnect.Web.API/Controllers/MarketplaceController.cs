using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Facade.Marketplace;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/marketplace")]
[Authorize(Policy = ApplicationPermissions.ListingCreate)]
public sealed class MarketplaceController(IMarketplaceService marketplace) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MarketplaceListingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarketplaceListingResponse>>> Browse(
        [FromQuery] string? search,
        [FromQuery] MarketplaceCategory? category,
        CancellationToken cancellationToken)
    {
        var listings = await marketplace.BrowseAsync(search, category, cancellationToken);
        return Ok(listings.Select(ToResponse).ToArray());
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<MarketplaceListingResponse>>> Mine(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var listings = await marketplace.GetMineAsync(userId, cancellationToken);
        return Ok(listings.Select(ToResponse).ToArray());
    }

    [HttpGet("{listingId:int}")]
    public async Task<ActionResult<MarketplaceListingResponse>> Get(
        int listingId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var listing = await marketplace.GetByIdAsync(listingId, userId, cancellationToken);
        return listing is null ? NotFound() : Ok(ToResponse(listing));
    }

    [HttpPost]
    [ProducesResponseType<MarketplaceListingResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MarketplaceListingResponse>> Create(
        MarketplaceListingRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.CreateAsync(userId, ToInput(request), cancellationToken);
        if (!result.Succeeded) return ProblemResult(result);
        var response = ToResponse(result.Item!);
        return CreatedAtAction(nameof(Get), new { listingId = response.Id }, response);
    }

    [HttpPut("{listingId:int}")]
    public async Task<ActionResult<MarketplaceListingResponse>> Update(
        int listingId,
        MarketplaceListingRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.UpdateAsync(listingId, userId, ToInput(request), cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [HttpPatch("{listingId:int}/status")]
    public async Task<ActionResult<MarketplaceListingResponse>> SetStatus(
        int listingId,
        SetMarketplaceListingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.SetStatusAsync(
            listingId, userId, request.Status, isModerator: false, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    [Authorize(Policy = ApplicationPermissions.ListingModerate)]
    [HttpPatch("{listingId:int}/moderate-remove")]
    public async Task<ActionResult<MarketplaceListingResponse>> ModerateRemove(
        int listingId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.SetStatusAsync(
            listingId, userId, MarketplaceListingStatus.Removed, isModerator: true, cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static MarketplaceListingInput ToInput(MarketplaceListingRequest request) =>
        new(request.Title, request.Description, request.Category, request.Condition, request.Price, request.ImageUrl);

    private static MarketplaceListingResponse ToResponse(MarketplaceListingItem item) =>
        new(item.Id, item.SellerUserId, item.SellerEmail, item.Title, item.Description,
            item.Category, item.Condition, item.Price, item.ImageUrl, item.Status, item.CreatedAt);

    private ActionResult ProblemResult(MarketplaceOperationResult result)
    {
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden,
            new ProblemDetails { Detail = result.Error });
        return Conflict(new ProblemDetails { Detail = result.Error });
    }
}
