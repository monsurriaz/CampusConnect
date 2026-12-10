using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Reviews;
using CampusConnect.Web.UI.Models.Messaging;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using CampusConnect.Web.UI.Filters;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("marketplace")]
public sealed class MarketplaceController(
    MarketplaceApiClient apiClient,
    MessagingApiClient messagingApi,
    ReviewsApiClient reviewsApi,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet("", Name = "MarketplaceIndex")]
    public async Task<IActionResult> Index(string? search, MarketplaceCategory? category, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.BrowseAsync(token, search, category, cancellationToken);
        return View(new MarketplaceBrowseViewModel
        {
            Search = search,
            Category = category,
            Listings = result.Value?.Select(ToViewModel).ToArray() ?? [],
            ErrorMessage = result.Succeeded ? null : string.Join(" ", result.Errors)
        });
    }

    [HttpGet("new")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public IActionResult Create() => View("Edit", new MarketplaceListingFormViewModel());

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Create(MarketplaceListingFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("Edit", model);
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        model.ImageUrl = await SaveImageAsync(model.ImageFile, cancellationToken);
        if (!ModelState.IsValid) return View("Edit", model);
        var result = await apiClient.CreateAsync(token, ToRequest(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View("Edit", model);
        }

        TempData["StatusMessage"] = "Your listing was submitted for admin review. It will appear in the marketplace after approval.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet("{id:int}", Name = "MarketplaceDetails")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetAsync(token, id, cancellationToken);
        if (!result.Succeeded) return NotFound();
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        return View(ToViewModel(result.Value!));
    }

    [HttpGet("{id:int}/edit")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetAsync(token, id, cancellationToken);
        if (!result.Succeeded) return NotFound();
        if (result.Value!.SellerUserId != CurrentUserId()) return Forbid();
        return View(new MarketplaceListingFormViewModel
        {
            Id = result.Value.Id, Title = result.Value.Title, Description = result.Value.Description,
            Kind = result.Value.Kind, ServiceCategory = result.Value.ServiceCategory,
            Category = result.Value.Category, Condition = result.Value.Condition, Price = result.Value.Price,
            ImageUrl = result.Value.ImageUrl, TrackInventory = result.Value.TrackInventory,
            InventoryQuantity = result.Value.InventoryQuantity
        });
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Edit(int id, MarketplaceListingFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var current = await apiClient.GetAsync(token, id, cancellationToken);
        if (!current.Succeeded || current.Value!.SellerUserId != CurrentUserId()) return NotFound();
        var previousImageUrl = current.Value.ImageUrl;
        model.ImageUrl = previousImageUrl;
        if (model.ImageFile is not null)
        {
            model.ImageUrl = await SaveImageAsync(model.ImageFile, cancellationToken);
            if (!ModelState.IsValid) return View(model);
        }
        var result = await apiClient.UpdateAsync(token, id, ToRequest(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View(model);
        }
        if (model.ImageUrl != previousImageUrl) DeleteImage(previousImageUrl);
        TempData["StatusMessage"] = "Your changes were sent for review. The listing is hidden until approval.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, MarketplaceListingStatus status, CancellationToken cancellationToken)
    {
        if (status is not (MarketplaceListingStatus.Sold or MarketplaceListingStatus.Removed))
            return BadRequest();
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.SetStatusAsync(token, id, status, cancellationToken);
        if (!result.Succeeded) TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        else TempData["StatusMessage"] = status == MarketplaceListingStatus.Sold
            ? "The listing is marked as sold." : "The listing has been removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("mine")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMineAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View(result.Value?.Select(ToViewModel).ToArray() ?? []);
    }

    [HttpGet("{id:int}/purchase")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Purchase(int id, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetAsync(token, id, cancellationToken);
        if (!result.Succeeded || result.Value is null || result.Value.SellerUserId == CurrentUserId() || result.Value.Status != MarketplaceListingStatus.Available)
            return NotFound();
        return View(new MarketplacePurchaseFormViewModel { ListingId = id, ListingTitle = result.Value.Title, Price = result.Value.Price, Kind = result.Value.Kind, AvailableQuantity = result.Value.TrackInventory ? result.Value.InventoryQuantity : null });
    }

    [HttpPost("{id:int}/purchase")]
    [Authorize(Roles = ApplicationRoles.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Purchase(int id, MarketplacePurchaseFormViewModel model, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var listing = await apiClient.GetAsync(token, id, cancellationToken);
        if (!listing.Succeeded || listing.Value is null || listing.Value.SellerUserId == CurrentUserId()) return NotFound();
        model.ListingId = id; model.ListingTitle = listing.Value.Title; model.Price = listing.Value.Price; model.Kind = listing.Value.Kind; model.AvailableQuantity = listing.Value.TrackInventory ? listing.Value.InventoryQuantity : null;
        if (model.AvailableQuantity.HasValue && model.Quantity > model.AvailableQuantity.Value)
            ModelState.AddModelError(nameof(model.Quantity), "The requested quantity exceeds the available stock.");
        if (!ModelState.IsValid) return View(model);
        var result = await apiClient.CreatePurchaseAsync(token, id, new(model.PaymentMethod, model.TransactionId, model.Note, model.Quantity), cancellationToken);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View(model); }
        TempData["StatusMessage"] = "Purchase request sent to the seller's CampusConnect inbox.";
        return RedirectToAction(nameof(Order), new { purchaseId = result.Value!.Id });
    }

    [HttpGet("purchases")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Purchases(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetPurchasesAsync(token, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        var reviews = await reviewsApi.MineAsync(token, cancellationToken);
        var reviewed = reviews.Value?.Where(x => x.Kind == "Marketplace").Select(x => x.ContextId).ToHashSet() ?? [];
        return View("Purchases", new MarketplacePurchasesPageViewModel(result.Value ?? [], reviewed));
    }

    [HttpGet("orders/{purchaseId:int}")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> Order(int purchaseId, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        var order = await apiClient.GetPurchaseAsync(token, purchaseId, cancellationToken);
        if (!order.Succeeded || order.Value is null) return NotFound();
        var conversation = await messagingApi.OpenServiceConversationAsync(token, "purchase", purchaseId, cancellationToken);
        if (!conversation.Succeeded || conversation.Value is null)
        {
            ViewData["ServiceError"] = string.Join(" ", conversation.Errors);
            return View("Order", new MarketplaceOrderPageViewModel(order.Value,
                new ConversationApiItem(0, string.Empty, string.Empty, null, string.Empty, DateTime.UtcNow, 0, "purchase", purchaseId, $"Marketplace order · {order.Value.ListingTitle}", false), [], CurrentUserId() ?? string.Empty));
        }
        var details = await messagingApi.GetAsync(token, conversation.Value.Id, cancellationToken);
        if (!details.Succeeded || details.Value is null) ViewData["ServiceError"] = string.Join(" ", details.Errors);
        else await messagingApi.MarkReadAsync(token, conversation.Value.Id, cancellationToken);
        return View("Order", new MarketplaceOrderPageViewModel(order.Value, details.Value?.Conversation ?? conversation.Value,
            details.Value?.Messages ?? [], CurrentUserId() ?? string.Empty));
    }

    [HttpPost("orders/{purchaseId:int}/messages")]
    [Authorize(Roles = ApplicationRoles.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendOrderMessage(int purchaseId, string body, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var conversation = await messagingApi.OpenServiceConversationAsync(token, "purchase", purchaseId, cancellationToken);
        if (!conversation.Succeeded || conversation.Value is null)
            TempData["ErrorMessage"] = string.Join(" ", conversation.Errors);
        else
        {
            var sent = await messagingApi.SendAsync(token, conversation.Value.Id, new(body), cancellationToken);
            if (!sent.Succeeded) TempData["ErrorMessage"] = string.Join(" ", sent.Errors);
        }
        return RedirectToAction(nameof(Order), new { purchaseId });
    }

    [HttpPost("orders/{purchaseId:int}/delivered")]
    [Authorize(Roles = ApplicationRoles.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkOrderDelivered(int purchaseId, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.MarkPurchaseDeliveredAsync(token, purchaseId, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Order marked delivered. The discussion remains available as read-only history."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Order), new { purchaseId });
    }

    [HttpGet("purchase-inbox")]
    [Authorize(Roles = ApplicationRoles.Student)]
    public async Task<IActionResult> PurchaseInbox(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetPurchaseInboxAsync(token, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View("PurchaseInbox", result.Value ?? []);
    }

    [HttpPost("purchases/{purchaseId:int}/respond")]
    [Authorize(Roles = ApplicationRoles.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondPurchase(int purchaseId, bool accept, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.RespondPurchaseAsync(token, purchaseId, accept, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? (accept ? "Purchase accepted; the reserved quantity is confirmed and stock was updated." : "Purchase request declined; reserved stock was released.")
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(PurchaseInbox));
    }

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static MarketplaceApiRequest ToRequest(MarketplaceListingFormViewModel model) =>
        new(model.Title, model.Description, model.Kind, model.Kind == MarketplaceListingKind.Service ? model.ServiceCategory : null, model.Category, model.Condition, model.Price,
            MarketplaceListingMode.Sale, null, model.ImageUrl, model.TrackInventory, model.TrackInventory ? model.InventoryQuantity : null);

    private static MarketplaceListingViewModel ToViewModel(MarketplaceApiListing item) => new()
    {
        Id = item.Id, SellerUserId = item.SellerUserId, SellerEmail = item.SellerEmail,
        Title = item.Title, Description = item.Description, Kind = item.Kind, ServiceCategory = item.ServiceCategory, Category = item.Category,
        Condition = item.Condition, Price = item.Price, Mode = item.Mode,
        DailyRentalRate = item.DailyRentalRate, ImageUrl = item.ImageUrl,
        Status = item.Status, CreatedAt = item.CreatedAt,
        ReviewNotes = item.ReviewNotes, ReviewedAt = item.ReviewedAt,
        TrackInventory = item.TrackInventory, InventoryQuantity = item.InventoryQuantity
    };

    private async Task<string?> SaveImageAsync(IFormFile? image, CancellationToken cancellationToken)
    {
        if (image is null) return null;
        if (image.Length is <= 0 or > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(MarketplaceListingFormViewModel.ImageFile), "Choose an image no larger than 5 MB.");
            return null;
        }

        var header = new byte[12];
        await using var input = image.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = await input.ReadAsync(header.AsMemory(bytesRead), cancellationToken);
            if (read == 0) break;
            bytesRead += read;
        }
        var extension = GetImageExtension(header.AsSpan(0, bytesRead));
        if (extension is null)
        {
            ModelState.AddModelError(nameof(MarketplaceListingFormViewModel.ImageFile), "Use a JPEG, PNG, or WebP image.");
            return null;
        }

        var fileName = $"{Guid.NewGuid():N}.{extension}";
        var directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", "marketplace");
        Directory.CreateDirectory(directory);
        var fullPath = Path.Combine(directory, fileName);
        input.Position = 0;
        try
        {
            await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await input.CopyToAsync(output, cancellationToken);
            }
        }
        catch (IOException)
        {
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            ModelState.AddModelError(nameof(MarketplaceListingFormViewModel.ImageFile), "The photo could not be saved. Please try again.");
            return null;
        }
        return $"/uploads/marketplace/{fileName}";
    }

    private static string? GetImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff) return "jpg";
        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8)) return "webp";
        return null;
    }

    private void DeleteImage(string? imageUrl)
    {
        const string prefix = "/uploads/marketplace/";
        if (imageUrl is null || !imageUrl.StartsWith(prefix, StringComparison.Ordinal)) return;
        var fileName = imageUrl[prefix.Length..];
        if (fileName != Path.GetFileName(fileName)) return;
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var fullPath = Path.Combine(root, "uploads", "marketplace", fileName);
        if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
    }
}
