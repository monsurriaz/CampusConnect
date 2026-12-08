using System.Security.Claims;
using CampusConnect.Facade.StudentConnections;
using CampusConnect.Framework.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/connections"), Authorize(Roles = ApplicationRoles.Student)]
public sealed class StudentConnectionsController(IStudentConnectionService connections) : ControllerBase
{
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<StudentConnectionItem>>> Search([FromQuery] string? q, CancellationToken ct) =>
        Ok(await connections.SearchAsync(UserId(), q, ct));

    [HttpGet("incoming")]
    public async Task<ActionResult<IReadOnlyList<StudentConnectionItem>>> Incoming(CancellationToken ct) =>
        Ok(await connections.GetIncomingAsync(UserId(), ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudentConnectionItem>>> Mine(CancellationToken ct) =>
        Ok(await connections.GetConnectionsAsync(UserId(), ct));

    [HttpPost("{userId}")]
    public async Task<IActionResult> Send(string userId, CancellationToken ct)
    {
        var result = await connections.SendAsync(UserId(), userId, ct);
        return result.Succeeded ? Ok(new { succeeded = true }) : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error }) : Conflict(new ProblemDetails { Detail = result.Error });
    }

    [HttpPost("{requestId:int}/respond")]
    public async Task<IActionResult> Respond(int requestId, RespondToStudentConnectionRequest request, CancellationToken ct)
    {
        var result = await connections.RespondAsync(UserId(), requestId, request.Accept, ct);
        return result.Succeeded ? Ok(new { succeeded = true }) : result.NotFound ? NotFound(new ProblemDetails { Detail = result.Error }) : Conflict(new ProblemDetails { Detail = result.Error });
    }

    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
}

public sealed record RespondToStudentConnectionRequest(bool Accept);
