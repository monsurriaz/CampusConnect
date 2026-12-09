using System.Security.Claims;
using CampusConnect.Facade.Events;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/events"), Authorize(Roles = ApplicationRoles.Student + "," + ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
public sealed class CampusEventsController(ICampusEventService events) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CampusEventResponse>>> List(CancellationToken ct) =>
        Ok((await events.ListAsync(UserId(), IsAdmin(), ct)).Select(ToResponse));
    [HttpGet("mine"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<ActionResult<IReadOnlyList<CampusEventResponse>>> Mine(CancellationToken ct) =>
        Ok((await events.GetMineAsync(UserId(), ct)).Select(ToResponse));
    [HttpGet("{id:int}/registrations"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<ActionResult<IReadOnlyList<CampusEventAttendee>>> Attendees(int id, CancellationToken ct)
    {
        var item = await events.GetAsync(id, UserId(), true, ct);
        if (!item.Succeeded) return NotFound();
        return Ok(await events.GetAttendeesAsync(id, ct));
    }
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CampusEventResponse>> Get(int id, CancellationToken ct)
    {
        var result = await events.GetAsync(id, UserId(), IsAdmin(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : NotFound(new ProblemDetails { Detail = result.Error });
    }
    [HttpPost, Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<ActionResult<CampusEventResponse>> Create(SaveCampusEventRequest request, CancellationToken ct)
    {
        var result = await events.SaveAsync(null, UserId(), ToInput(request), ct);
        return result.Succeeded ? CreatedAtAction(nameof(Get), new { id = result.Item!.Id }, ToResponse(result.Item)) : BadRequest(new ProblemDetails { Detail = result.Error });
    }
    [HttpPut("{id:int}"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<ActionResult<CampusEventResponse>> Update(int id, SaveCampusEventRequest request, CancellationToken ct)
    {
        var result = await events.SaveAsync(id, UserId(), ToInput(request), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error }) : BadRequest(new ProblemDetails { Detail = result.Error });
    }
    [HttpDelete("{id:int}"), Authorize(Roles = ApplicationRoles.Administrator + "," + ApplicationRoles.Volunteer)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await events.DeleteAsync(id, ct);
        return result.Succeeded ? NoContent() : NotFound(new ProblemDetails { Detail = result.Error });
    }
    [HttpPost("{id:int}/register")]
    public async Task<ActionResult<CampusEventResponse>> Register(int id, CancellationToken ct)
    {
        var result = await events.RegisterAsync(id, UserId(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error })
            : result.Forbidden ? Forbid() : Conflict(new ProblemDetails { Detail = result.Error });
    }
    [HttpDelete("{id:int}/register")]
    public async Task<ActionResult<CampusEventResponse>> Cancel(int id, CancellationToken ct)
    {
        var result = await events.CancelRegistrationAsync(id, UserId(), ct);
        return result.Succeeded ? Ok(ToResponse(result.Item!)) : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error }) : Conflict(new ProblemDetails { Detail = result.Error });
    }
    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
    private bool IsAdmin() => User.IsInRole(ApplicationRoles.Administrator);
    private static CampusEventInput ToInput(SaveCampusEventRequest x) => new(x.Title, x.Description, x.Location, x.StartsAt, x.EndsAt, x.Capacity, x.IsPublished);
    private static CampusEventResponse ToResponse(CampusEventItem x) => new(x.Id, x.Title, x.Description, x.Location, x.StartsAt, x.EndsAt, x.Capacity, x.IsPublished, x.OrganizerName, x.RegisteredCount, x.IsRegistered);
}
