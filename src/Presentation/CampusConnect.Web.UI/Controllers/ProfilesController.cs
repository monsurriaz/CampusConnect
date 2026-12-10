using System.Security.Claims;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Models.Reviews;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
[Route("profiles")]
public sealed class ProfilesController(
    StudentProfileApiClient apiClient,
    ReviewsApiClient reviewsApi,
    StudentConnectionsApiClient connectionsApi,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet("me", Name = "MyStudentProfile")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMineAsync(token, cancellationToken);
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        var tutorOffers = await apiClient.GetMyTutorOffersAsync(token, cancellationToken);
        var reviews = await reviewsApi.ForUserAsync(token, CurrentUserId() ?? string.Empty, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        return View("Mine", new StudentProfilePageViewModel(
            result.Value?.Profile, result.Value?.Exists == true, IsOwner: true, CurrentUserId(), tutorOffers.Value ?? [], Reviews: reviews.Value ?? []));
    }

    [HttpGet("edit")]
    [Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
    public async Task<IActionResult> Edit(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMineAsync(token, cancellationToken);
        if (!result.Succeeded)
        {
            ViewData["ServiceError"] = string.Join(" ", result.Errors);
            return View(new StudentProfileEditViewModel());
        }
        return View(ToEditViewModel(result.Value!.Profile));
    }

    [HttpPost("edit")]
    [Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Edit(StudentProfileEditViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");

        var existing = await apiClient.GetMineAsync(token, cancellationToken);
        if (!existing.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", existing.Errors));
            return View(model);
        }
        var oldImageUrl = existing.Value?.Profile?.ProfileImageUrl;
        model.ProfileImageUrl = oldImageUrl;
        var newImageUrl = await SaveImageAsync(model.Photo, CurrentUserId(), cancellationToken);
        if (model.Photo is not null && newImageUrl is null) return View(model);
        var imageUrl = newImageUrl ?? oldImageUrl;
        var result = await apiClient.SaveMineAsync(token, new StudentProfileApiInput(
            model.FirstName, model.LastName, model.Username, model.Department, model.Program,
            model.AcademicBatch, model.Bio, imageUrl, model.OffersTutoring,
            model.TutoringSubjects, model.TutoringIntroduction, model.TutoringHourlyRate,
            model.TutoringAvailability), cancellationToken);
        if (!result.Succeeded)
        {
            if (newImageUrl is not null) DeleteImage(newImageUrl, CurrentUserId());
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            model.ProfileImageUrl = oldImageUrl;
            return View(model);
        }

        TempData["StatusMessage"] = "Your student profile has been saved.";
        return RedirectToAction(nameof(Mine));
    }

    [AllowAnonymous]
    [HttpGet("{userId}", Name = "PublicStudentProfile")]
    public async Task<IActionResult> Public(string userId, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        var result = await apiClient.GetPublicAsync(token, userId, cancellationToken);
        if (!result.Succeeded) return NotFound();
        var profile = result.Value!.Profile;
        if (profile?.Username is not null && !string.Equals(profile.Username, userId, StringComparison.OrdinalIgnoreCase))
            return RedirectToRoute("PublicStudentProfile", new { userId = profile.Username });
        var canUseStudentFeatures = !string.IsNullOrWhiteSpace(token) && User.IsInRole(ApplicationRoles.Student);
        var tutorOffers = canUseStudentFeatures ? await apiClient.GetTutorOffersForStudentAsync(token!, profile?.UserId ?? userId, cancellationToken) : null;
        var reviews = canUseStudentFeatures ? await reviewsApi.ForUserAsync(token!, profile?.UserId ?? userId, cancellationToken) : null;
        var connectionState = "None";
        var connectionIncoming = false;
        if (canUseStudentFeatures && profile is not null)
        {
            var connectionResult = await connectionsApi.SearchAsync(token!, profile.UserId, cancellationToken);
            var connection = connectionResult.Value?.SingleOrDefault(item => item.UserId == profile.UserId);
            if (connection is not null)
            {
                connectionState = connection.State == "Accepted" ? "Connected" : connection.State;
                connectionIncoming = connection.IsIncoming;
            }
        }
        return View("Public", new StudentProfilePageViewModel(
            profile, result.Value.Exists, profile?.UserId == CurrentUserId(), profile?.UserId ?? userId, tutorOffers?.Value ?? [], Reviews: reviews?.Value ?? [],
            ConnectionState: connectionState, ConnectionIsIncoming: connectionIncoming));
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static StudentProfileEditViewModel ToEditViewModel(StudentProfileApiItem? profile) => new()
    {
        FirstName = profile?.FirstName ?? string.Empty,
        LastName = profile?.LastName ?? string.Empty,
        Username = profile?.Username,
        Department = profile?.Department,
        Program = profile?.Program,
        AcademicBatch = profile?.AcademicBatch,
        Bio = profile?.Bio,
        ProfileImageUrl = profile?.ProfileImageUrl,
        OffersTutoring = profile?.OffersTutoring == true,
        TutoringSubjects = profile?.TutoringSubjects,
        TutoringIntroduction = profile?.TutoringIntroduction,
        TutoringHourlyRate = profile?.TutoringHourlyRate,
        TutoringAvailability = profile?.TutoringAvailability
    };

    private async Task<string?> SaveImageAsync(IFormFile? image, string? userId, CancellationToken cancellationToken)
    {
        if (image is null) return null;
        if (string.IsNullOrWhiteSpace(userId))
        {
            ModelState.AddModelError(string.Empty, "Your account could not be identified. Please sign in again.");
            return null;
        }
        if (image.Length is <= 0 or > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(StudentProfileEditViewModel.Photo), "Choose an image no larger than 5 MB.");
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
            ModelState.AddModelError(nameof(StudentProfileEditViewModel.Photo), "Use a JPEG, PNG, or WebP image.");
            return null;
        }

        var fileName = $"{Guid.NewGuid():N}.{extension}";
        var directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", "profiles", userId);
        Directory.CreateDirectory(directory);
        var fullPath = Path.Combine(directory, fileName);
        input.Position = 0;
        try
        {
            await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await input.CopyToAsync(output, cancellationToken);
        }
        catch (IOException)
        {
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            ModelState.AddModelError(nameof(StudentProfileEditViewModel.Photo), "The photo could not be saved. Please try again.");
            return null;
        }
        return $"/uploads/profiles/{userId}/{fileName}";
    }

    private static string? GetImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff) return "jpg";
        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header.Slice(8, 4).SequenceEqual("WEBP"u8)) return "webp";
        return null;
    }

    private void DeleteImage(string? imageUrl, string? userId)
    {
        if (imageUrl is null || string.IsNullOrWhiteSpace(userId)) return;
        var prefix = $"/uploads/profiles/{userId}/";
        if (!imageUrl.StartsWith(prefix, StringComparison.Ordinal)) return;
        var fileName = imageUrl[prefix.Length..];
        if (fileName != Path.GetFileName(fileName)) return;
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var fullPath = Path.Combine(root, "uploads", "profiles", fileName);
        if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
    }
}
