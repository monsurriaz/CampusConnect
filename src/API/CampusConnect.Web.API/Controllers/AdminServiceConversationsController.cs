using System.Security.Claims;
using System.Globalization;
using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Students;
using CampusConnect.Framework.Constants;
using CampusConnect.Web.API.Contracts.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Web.API.Controllers;

[ApiController, Route("api/admin/service-conversations"), Authorize(Policy = ApplicationPermissions.ServiceConversationReadAll)]
public sealed class AdminServiceConversationsController(ApplicationDbContext db) : ControllerBase
{
    private static readonly string[] ServiceTypes = ["tutoring", "resource", "purchase"];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceConversationReviewItem>>> List(CancellationToken ct)
    {
        var items = await db.DirectConversations.AsNoTracking()
            .Where(x => x.ContextType != null && ServiceTypes.Contains(x.ContextType) && x.ContextId != null)
            .OrderByDescending(x => x.LastMessageAt)
            .Take(200)
            .Select(x => new ServiceConversationReviewItem(x.DirectConversationId, x.ContextType!, x.ContextId!.Value,
                x.ContextLabel ?? "Student exchange", 
                db.StudentProfiles.Where(p => p.UserId == x.ParticipantOneUserId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault() ?? "CampusConnect student",
                db.StudentProfiles.Where(p => p.UserId == x.ParticipantTwoUserId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault() ?? "CampusConnect student",
                x.LastMessageAt, db.DirectMessages.Count(m => m.DirectConversationId == x.DirectConversationId)))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("{id:int}/read")]
    public async Task<ActionResult<ServiceConversationReviewResult>> Read(int id, ReviewServiceConversationRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length is < 10 or > 500)
            return BadRequest(new ProblemDetails { Detail = "Explain the service issue in 10–500 characters before opening this discussion." });
        var conversation = await db.DirectConversations.AsNoTracking()
            .Where(x => x.DirectConversationId == id && x.ContextType != null && ServiceTypes.Contains(x.ContextType) && x.ContextId != null)
            .Select(x => new ServiceConversationReviewItem(x.DirectConversationId, x.ContextType!, x.ContextId!.Value,
                x.ContextLabel ?? "Student exchange",
                db.StudentProfiles.Where(p => p.UserId == x.ParticipantOneUserId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault() ?? "CampusConnect student",
                db.StudentProfiles.Where(p => p.UserId == x.ParticipantTwoUserId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault() ?? "CampusConnect student",
                x.LastMessageAt, db.DirectMessages.Count(m => m.DirectConversationId == x.DirectConversationId)))
            .SingleOrDefaultAsync(ct);
        if (conversation is null) return NotFound();

        var viewedAt = DateTime.UtcNow;
        db.ServiceConversationAccessAudits.Add(new ServiceConversationAccessAudit
        {
            StaffUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            DirectConversationId = id,
            Reason = request.Reason.Trim(),
            ViewedAtUtc = viewedAt
        });
        await db.SaveChangesAsync(ct);

        var messages = await db.DirectMessages.AsNoTracking().Where(x => x.DirectConversationId == id)
            .OrderBy(x => x.SentAt)
            .Select(x => new ServiceConversationMessageItem(x.DirectMessageId, x.SenderUserId,
                db.StudentProfiles.Where(p => p.UserId == x.SenderUserId).Select(p => p.FirstName + " " + p.LastName).FirstOrDefault() ?? "CampusConnect student",
                x.Body, x.SentAt))
            .ToListAsync(ct);
        return Ok(new ServiceConversationReviewResult(conversation, messages, request.Reason.Trim(), viewedAt));
    }

    [HttpGet("audit"), Authorize(Roles = ApplicationRoles.Administrator)]
    public async Task<ActionResult<IReadOnlyList<ServiceConversationAuditItem>>> Audit(CancellationToken ct)
    {
        var records = await db.ServiceConversationAccessAudits.AsNoTracking()
            .OrderByDescending(x => x.ViewedAtUtc).Take(100)
            .Select(x => new
            {
                x.ServiceConversationAccessAuditId,
                x.StaffUserId,
                x.DirectConversationId,
                x.Reason,
                x.ViewedAtUtc,
                StaffName = db.StudentProfiles.Where(p => p.UserId == x.StaffUserId)
                    .Select(p => (p.FirstName + " " + p.LastName).Trim()).FirstOrDefault(),
                Email = db.Users.Where(u => u.Id == x.StaffUserId).Select(u => u.Email).FirstOrDefault(),
                ContextLabel = db.DirectConversations.Where(c => c.DirectConversationId == x.DirectConversationId)
                    .Select(c => c.ContextLabel).FirstOrDefault()
            })
            .ToListAsync(ct);
        var items = records.Select(x => new ServiceConversationAuditItem(x.ServiceConversationAccessAuditId,
            x.StaffUserId, ResolveStaffName(x.StaffName, x.Email), x.DirectConversationId,
            x.ContextLabel ?? "Student exchange", x.Reason, x.ViewedAtUtc)).ToArray();
        return Ok(items);
    }

    [HttpGet("{id:int}/audit")]
    public async Task<ActionResult<IReadOnlyList<ServiceConversationAuditItem>>> AuditConversation(int id, CancellationToken ct)
    {
        var exists = await db.DirectConversations.AsNoTracking().AnyAsync(x => x.DirectConversationId == id
            && x.ContextType != null && ServiceTypes.Contains(x.ContextType) && x.ContextId != null, ct);
        if (!exists) return NotFound();

        var records = await db.ServiceConversationAccessAudits.AsNoTracking()
            .Where(x => x.DirectConversationId == id)
            .OrderByDescending(x => x.ViewedAtUtc)
            .Select(x => new
            {
                x.ServiceConversationAccessAuditId,
                x.StaffUserId,
                x.DirectConversationId,
                x.Reason,
                x.ViewedAtUtc,
                StaffName = db.StudentProfiles.Where(p => p.UserId == x.StaffUserId)
                    .Select(p => (p.FirstName + " " + p.LastName).Trim()).FirstOrDefault(),
                Email = db.Users.Where(u => u.Id == x.StaffUserId).Select(u => u.Email).FirstOrDefault(),
                ContextLabel = db.DirectConversations.Where(c => c.DirectConversationId == x.DirectConversationId)
                    .Select(c => c.ContextLabel).FirstOrDefault()
            })
            .ToListAsync(ct);
        var items = records.Select(x => new ServiceConversationAuditItem(x.ServiceConversationAccessAuditId,
            x.StaffUserId, ResolveStaffName(x.StaffName, x.Email), x.DirectConversationId,
            x.ContextLabel ?? "Student exchange", x.Reason, x.ViewedAtUtc)).ToArray();
        return Ok(items);
    }

    private static string ResolveStaffName(string? profileName, string? email)
    {
        if (!string.IsNullOrWhiteSpace(profileName)) return profileName.Trim();
        var userLabel = email?.Split('@', 2)[0].Replace('.', ' ').Replace('_', ' ').Replace('-', ' ').Trim();
        if (string.IsNullOrWhiteSpace(userLabel)) return "Staff member";
        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(userLabel.ToLowerInvariant());
    }
}
