using System.Security.Claims;
using CampusConnect.Facade.Marketplace;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/marketplace-purchases"), Authorize(Roles = ApplicationRoles.Student)]
public sealed class MarketplacePurchasesController(IMarketplacePurchaseService purchases) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<PurchaseResponse>>> Mine(CancellationToken ct) =>
        Ok((await purchases.GetMineAsync(UserId(), ct)).Select(ToResponse));

    [HttpGet("inbox")]
    public async Task<ActionResult<IReadOnlyList<PurchaseResponse>>> Inbox(CancellationToken ct) =>
        Ok((await purchases.GetInboxAsync(UserId(), ct)).Select(ToResponse));

    [HttpGet("{purchaseId:int}")]
    public async Task<ActionResult<PurchaseResponse>> Get(int purchaseId, CancellationToken ct)
    {
        var result = await purchases.GetByIdAsync(purchaseId, UserId(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("{listingId:int}")]
    public async Task<ActionResult<PurchaseResponse>> Create(int listingId, CreatePurchaseRequest request, CancellationToken ct)
    {
        var result = await purchases.CreateAsync(listingId, UserId(), new(request.PaymentMethod, request.TransactionId, request.Note, request.Quantity), ct);
        if (!result.Succeeded) return Failure(result);
        return CreatedAtAction(nameof(Mine), ToResponse(result.Item!));
    }

    [HttpPost("{purchaseId:int}/respond")]
    public async Task<ActionResult<PurchaseResponse>> Respond(int purchaseId, PurchaseDecisionRequest request, CancellationToken ct)
    {
        var result = await purchases.RespondAsync(purchaseId, UserId(), request.Accept, ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    [HttpPost("{purchaseId:int}/delivered")]
    public async Task<ActionResult<PurchaseResponse>> MarkDelivered(int purchaseId, CancellationToken ct)
    {
        var result = await purchases.MarkDeliveredAsync(purchaseId, UserId(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : Failure(result);
    }

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
    private static PurchaseResponse ToResponse(PurchaseItem x) => new(x.Id, x.ListingId, x.ListingTitle, x.Price, x.BuyerUserId, x.SellerUserId, x.PaymentMethod, x.TransactionId, x.Note, x.Status, x.CreatedAt, x.RespondedAt, x.Quantity);
    private ActionResult Failure(PurchaseResult result) => result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error }) : result.Forbidden ? Forbid() : Conflict(new ProblemDetails { Detail = result.Error });
}
