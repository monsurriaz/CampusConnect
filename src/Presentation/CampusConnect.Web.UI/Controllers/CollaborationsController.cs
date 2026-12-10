using System.Security.Claims;
using CampusConnect.Entities.Enums;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.UI.Models.Collaborations;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Authorize(Roles = ApplicationRoles.Student)]
[TypeFilter(typeof(VerifiedStudentFeatureFilter))]
[Route("collaborations")]
public sealed class CollaborationsController(CollaborationApiClient apiClient) : Controller
{
    [HttpGet("", Name = "CollaborationsIndex")]
    public async Task<IActionResult> Index(string? search, CollaborationKind? kind, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.BrowseAsync(token, search, kind, cancellationToken);
        return View(new CollaborationBrowseViewModel(search, kind, result.Value ?? [],
            result.Succeeded ? null : string.Join(" ", result.Errors)));
    }

    [HttpGet("new")]
    public IActionResult Create() => View(new CollaborationFormViewModel());

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CollaborationFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.CreateAsync(token, new(
            model.Kind, model.Title, model.Topic, model.Description,
            model.RequiredSkills, model.Schedule, model.MaximumMembers), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View(model);
        }
        TempData["StatusMessage"] = "Your collaboration is now open for applications.";
        return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetAsync(token, id, cancellationToken);
        if (!result.Succeeded || result.Value is null) return NotFound();
        if (result.Value.CreatorUserId != CurrentUserId()) return Forbid();
        var item = result.Value;
        return View("Create", new CollaborationFormViewModel { Id = item.Id,
            Kind = Enum.TryParse<CollaborationKind>(item.Kind, out var kind) ? kind : CollaborationKind.StudyGroup,
            Title = item.Title, Topic = item.Topic, Description = item.Description,
            RequiredSkills = item.RequiredSkills, Schedule = item.Schedule, MaximumMembers = item.MaximumMembers });
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CollaborationFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        if (!ModelState.IsValid) return View("Create", model);
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.UpdateAsync(token, id, new(model.Kind, model.Title, model.Topic,
            model.Description, model.RequiredSkills, model.Schedule, model.MaximumMembers), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return View("Create", model);
        }
        TempData["StatusMessage"] = "Your collaboration details have been updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("{id:int}", Name = "CollaborationDetails")]
    public async Task<IActionResult> Details(
        int id, CollaborationApplicationFormViewModel? applicationForm, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetAsync(token, id, cancellationToken);
        if (!result.Succeeded || result.Value is null) return NotFound();
        var item = result.Value;
        var isCreator = item.CreatorUserId == CurrentUserId();
        IReadOnlyList<CollaborationApplicationApiItem> applications = [];
        string? applicationsError = null;
        IReadOnlyList<CollaborationChatMessageApiItem>? chatMessages = null;
        string? chatError = null;
        if (isCreator)
        {
            var applicationsResult = await apiClient.GetApplicationsAsync(token, id, cancellationToken);
            applications = applicationsResult.Value ?? [];
            if (!applicationsResult.Succeeded) applicationsError = string.Join(" ", applicationsResult.Errors);
        }
        if (isCreator || item.MyApplicationStatus == "Accepted")
        {
            var chatResult = await apiClient.GetMessagesAsync(token, id, cancellationToken);
            chatMessages = chatResult.Value ?? [];
            if (!chatResult.Succeeded) chatError = string.Join(" ", chatResult.Errors);
        }
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        ViewData["ErrorMessage"] = TempData["ErrorMessage"];
        return View(new CollaborationDetailsViewModel(
            item, isCreator, applications, applicationForm ?? new(), applicationsError, chatMessages, chatError));
    }

    [HttpPost("{id:int}/applications")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(
        int id, [Bind(Prefix = "ApplicationForm")] CollaborationApplicationFormViewModel model,
        CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        if (!ModelState.IsValid)
            return await Details(id, model, cancellationToken);
        var result = await apiClient.ApplyAsync(token, id, new(model.Message), cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Your application was sent to the creator. You can track it under My collaborations."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.GetMineAsync(token, cancellationToken);
        ViewData["StatusMessage"] = TempData["StatusMessage"];
        if (!result.Succeeded) ViewData["ServiceError"] = string.Join(" ", result.Errors);
        return View(result.Value ?? []);
    }

    [HttpPost("applications/{applicationId:int}/decision")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(
        int applicationId, int opportunityId, bool accept, string? decisionNote,
        CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.DecideAsync(token, applicationId,
            new CollaborationDecisionApiInput(accept, decisionNote), cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? accept ? "The student was added to your collaboration." : "The application was declined."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id = opportunityId });
    }

    [HttpPost("{id:int}/close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.CloseAsync(token, id, cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Applications are now closed for this collaboration."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/messages"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(int id, string body, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync();
        if (token is null) return RedirectToAction("Login", "Auth");
        var result = await apiClient.SendMessageAsync(token, id, new CollaborationChatMessageApiInput(body), cancellationToken);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Your group message was sent."
            : string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<string?> GetTokenAsync() => HttpContext.GetTokenAsync("access_token");
    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
