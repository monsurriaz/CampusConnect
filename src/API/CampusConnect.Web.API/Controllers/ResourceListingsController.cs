using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Facade.Marketplace;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController]
[Route("api/resources")]
[Authorize(Policy = ApplicationPermissions.ResourceView)]
public sealed class ResourceListingsController(IMarketplaceService marketplace) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MarketplaceListingResponse>>> Browse(
        [FromQuery] string? search,
        [FromQuery] MarketplaceCategory? category,
        CancellationToken cancellationToken)
    {
        var listings = await marketplace.BrowseResourcesAsync(search, category, cancellationToken);
        return Ok(listings.Select(ToResponse).ToArray());
    }

    [Authorize(Policy = ApplicationPermissions.ResourceCreate)]
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<MarketplaceListingResponse>>> Mine(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var listings = await marketplace.GetMyResourcesAsync(userId, cancellationToken);
        return Ok(listings.Select(ToResponse).ToArray());
    }

    [HttpGet("{listingId:int}")]
    public async Task<ActionResult<MarketplaceListingResponse>> Get(int listingId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var item = await marketplace.GetByIdAsync(listingId, userId, cancellationToken);
        return item is null || item.Mode == MarketplaceListingMode.Sale
            ? NotFound()
            : Ok(ToResponse(item));
    }

    [Authorize(Policy = ApplicationPermissions.ResourceCreate)]
    [HttpPost]
    [ProducesResponseType<MarketplaceListingResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MarketplaceListingResponse>> Create(
        MarketplaceListingRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Mode == MarketplaceListingMode.Sale)
            return BadRequest(new ProblemDetails { Detail = "Choose a borrow or rent offer type." });
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.CreateAsync(userId, ToInput(request), cancellationToken);
        if (!result.Succeeded) return ProblemResult(result);
        var response = ToResponse(result.Item!);
        return CreatedAtAction(nameof(Get), new { listingId = response.Id }, response);
    }

    [Authorize(Policy = ApplicationPermissions.ResourceCreate)]
    [HttpPut("{listingId:int}")]
    public async Task<ActionResult<MarketplaceListingResponse>> Update(
        int listingId,
        MarketplaceListingRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Mode == MarketplaceListingMode.Sale)
            return BadRequest(new ProblemDetails { Detail = "Resource offers must be for borrowing or rental." });
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var result = await marketplace.UpdateAsync(listingId, userId, ToInput(request), cancellationToken);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : ProblemResult(result);
    }

    private string? GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private static MarketplaceListingInput ToInput(MarketplaceListingRequest request) =>
        new(request.Title, request.Description, MarketplaceListingKind.Product, null, request.Category, request.Condition, request.Price,
            request.Mode, request.DailyRentalRate, request.ImageUrl, request.TrackInventory, request.InventoryQuantity);

    private static MarketplaceListingResponse ToResponse(MarketplaceListingItem item) =>
        new(item.Id, item.SellerUserId, item.SellerEmail, item.Title, item.Description, item.Kind, item.ServiceCategory,
            item.Category, item.Condition, item.Price, item.Mode, item.DailyRentalRate,
            item.ImageUrl, item.Status, item.CreatedAt, item.ReviewNotes, item.ReviewedAt, item.TrackInventory, item.InventoryQuantity);

    private ActionResult ProblemResult(MarketplaceOperationResult result)
    {
        if (result.NotFound) return NotFound(new ProblemDetails { Detail = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Detail = result.Error });
        return Conflict(new ProblemDetails { Detail = result.Error });
    }
}
