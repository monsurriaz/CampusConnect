using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Administration;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("events")]
public sealed class CampusEventsController(CampusEventsApiClient api) : Controller
{
    [HttpGet("", Name = "CampusEventsIndex")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.ListAsync(token, ct);
        return View(new CampusEventListViewModel(result.Value ?? [], IsAdmin(), result.Succeeded ? null : string.Join(" ", result.Errors), TempData["StatusMessage"] as string));
    }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.GetAsync(token, id, ct);
        if (!result.Succeeded || result.Value is null) return NotFound();
        return View(new CampusEventDetailsViewModel(result.Value, IsAdmin(), result.Succeeded ? null : string.Join(" ", result.Errors), TempData["StatusMessage"] as string));
    }
    [HttpGet("manage"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<IActionResult> Manage(CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.MineAsync(token, ct);
        return View(new CampusEventListViewModel(result.Value ?? [], true, result.Succeeded ? null : string.Join(" ", result.Errors), TempData["StatusMessage"] as string));
    }
    [HttpGet("manage/new"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public IActionResult New() => View("Form", new CampusEventFormViewModel());
    [HttpGet("manage/{id:int}/edit"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var mine = await api.MineAsync(token, ct);
        var item = mine.Value?.SingleOrDefault(x => x.Id == id);
        return item is null ? NotFound() : View("Form", new CampusEventFormViewModel { Id = item.Id, Title = item.Title,
            Description = item.Description, Location = item.Location, StartsAt = item.StartsAt.ToLocalTime(),
            EndsAt = item.EndsAt?.ToLocalTime(), Capacity = item.Capacity, IsPublished = item.IsPublished });
    }
    [HttpGet("manage/{id:int}/attendees"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<IActionResult> Attendees(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var eventList = await api.MineAsync(token, ct);
        var item = eventList.Value?.SingleOrDefault(x => x.Id == id);
        if (item is null) return NotFound();
        var result = await api.AttendeesAsync(token, id, ct);
        return View(new CampusEventAttendeesViewModel(id, item.Title, result.Value ?? [], result.Succeeded ? null : string.Join(" ", result.Errors)));
    }
    [HttpPost("manage/save"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CampusEventFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", model);
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var input = new CampusEventFormApiInput(model.Title, model.Description, model.Location,
            new DateTimeOffset(DateTime.SpecifyKind(model.StartsAt, DateTimeKind.Local)).ToUniversalTime(),
            model.EndsAt is null ? null : new DateTimeOffset(DateTime.SpecifyKind(model.EndsAt.Value, DateTimeKind.Local)).ToUniversalTime(),
            model.Capacity, model.IsPublished);
        var result = await api.SaveAsync(token, model.Id, input, ct);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors)); return View("Form", model); }
        TempData["StatusMessage"] = model.IsPublished ? "The campus event is published." : "The event is saved as a draft.";
        return RedirectToAction(nameof(Manage));
    }
    [HttpPost("{id:int}/register"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int id, bool cancel, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.RegisterAsync(token, id, cancel, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? cancel ? "Your event registration was cancelled." : "You are registered for this event."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost("manage/{id:int}/delete"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var token = await GetTokenAsync(); if (token is null) return RedirectToAction("Login", "Auth");
        var result = await api.DeleteAsync(token, id, ct);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded ? "The event was removed." : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Manage));
    }
    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private bool IsAdmin() => User.IsInRole(ApplicationRoles.Administrator) || User.IsInRole(ApplicationRoles.Volunteer);
}
