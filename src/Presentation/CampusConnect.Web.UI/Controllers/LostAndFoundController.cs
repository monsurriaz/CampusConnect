using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.CommunityFeed;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student), Route("lost-and-found")]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
public sealed class LostAndFoundController(CommunityFeedApiClient api, IWebHostEnvironment environment) : Controller
{
    [HttpGet("", Name = "LostAndFoundIndex")]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.BrowseAsync(token, CommunityPostKind.LostAndFound, "Latest", ct, search);
        return View(new CommunityFeedPageViewModel(CommunityPostKind.LostAndFound, "Latest", result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors), search));
    }
    [HttpGet("new")]
    public IActionResult New() => View(new CommunityPostFormViewModel { Kind = CommunityPostKind.LostAndFound });
    [HttpPost("new"), ValidateAntiForgeryToken]
    public async Task<IActionResult> New(CommunityPostFormViewModel model, CancellationToken ct)
    {
        model.Kind = CommunityPostKind.LostAndFound;
        if (model.ReportType is not ("Lost" or "Found")) ModelState.AddModelError(nameof(model.ReportType), "Choose Lost or Found.");
        if (model.Title.Length > 115) ModelState.AddModelError(nameof(model.Title), "Title must be 115 characters or fewer so the report type fits.");
        if (!ModelState.IsValid) return View(model);
        if (!model.Title.StartsWith("Lost:", StringComparison.OrdinalIgnoreCase)
            && !model.Title.StartsWith("Found:", StringComparison.OrdinalIgnoreCase))
            model.Title = $"{model.ReportType}: {model.Title.Trim()}";
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        string? photoUrl = null;
        if (model.Photo is { Length: > 0 } photo)
        {
            if (photo.Length > 5 * 1024 * 1024) { ModelState.AddModelError(nameof(model.Photo), "Photo must be 5 MB or smaller."); return View(model); }
            var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            var mime = photo.ContentType.ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp")
                || mime is not ("image/jpeg" or "image/png" or "image/webp"))
            { ModelState.AddModelError(nameof(model.Photo), "Upload a JPG, PNG, or WebP image."); return View(model); }
            await using (var input = photo.OpenReadStream())
            {
                var header = new byte[12];
                var count = await input.ReadAsync(header, ct);
                var valid = extension switch
                {
                    ".jpg" or ".jpeg" => count >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                    ".png" => count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                    ".webp" => count >= 12 && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
                        && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
                    _ => false
                };
                if (!valid) { ModelState.AddModelError(nameof(model.Photo), "The uploaded file is not a valid image of that type."); return View(model); }
            }
            var folder = Path.Combine(environment.WebRootPath, "uploads", "lost-and-found");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            await using (var stream = System.IO.File.Create(Path.Combine(folder, fileName))) await photo.CopyToAsync(stream, ct);
            photoUrl = "/uploads/lost-and-found/" + fileName;
        }
        var result = await api.CreateAsync(token, new(model.Kind, model.Title, model.Body, model.Location, null, null, photoUrl), ct);
        if (!result.Succeeded)
        {
            if (photoUrl is not null) System.IO.File.Delete(Path.Combine(environment.WebRootPath, photoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View(model);
        }
        TempData["StatusMessage"] = "Your Lost & Found report is now visible to verified students.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet("{id:int}")]
    public IActionResult Details(int id) => RedirectToAction("Details", "CommunityFeed", new { id });
    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
}
