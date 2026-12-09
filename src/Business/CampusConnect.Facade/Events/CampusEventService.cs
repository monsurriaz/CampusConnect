using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Events;
using CampusConnect.Facade.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.Events;

public sealed class CampusEventService(ApplicationDbContext db, IUserNotificationService notifications) : ICampusEventService
{
    public Task<IReadOnlyList<CampusEventItem>> ListAsync(string userId, bool isAdmin, CancellationToken ct = default) =>
        Project(db.CampusEvents.AsNoTracking().Where(x => isAdmin || x.IsPublished), userId, ct);
    public Task<IReadOnlyList<CampusEventItem>> GetMineAsync(string userId, CancellationToken ct = default) =>
        Project(db.CampusEvents.AsNoTracking().Where(x => x.OrganizerUserId == userId), userId, ct);
    public async Task<IReadOnlyList<CampusEventAttendee>> GetAttendeesAsync(int id, CancellationToken ct = default) =>
        await (from registration in db.CampusEventRegistrations.AsNoTracking()
         join profile in db.StudentProfiles.AsNoTracking() on registration.StudentUserId equals profile.UserId
         join user in db.Users.AsNoTracking() on registration.StudentUserId equals user.Id
         where registration.CampusEventId == id && !registration.IsCancelled
         orderby registration.CreatedAt
         select new CampusEventAttendee(user.Id, profile.FirstName + " " + profile.LastName, user.Email ?? "", registration.CreatedAt))
            .ToListAsync(ct);
    public async Task<CampusEventResult> GetAsync(int id, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var query = db.CampusEvents.AsNoTracking().Where(x => x.CampusEventId == id && (isAdmin || x.IsPublished));
        var items = await Project(query, userId, ct);
        return items.Count == 0 ? new(null, "Event not found.", NotFound: true) : new(items[0], null);
    }
    public async Task<CampusEventResult> SaveAsync(int? id, string userId, CampusEventInput input, CancellationToken ct = default)
    {
        var title = input.Title?.Trim(); var description = input.Description?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 160) return new(null, "Event title is required and must be 160 characters or fewer.");
        if (string.IsNullOrWhiteSpace(description) || description.Length < 10 || description.Length > 4000) return new(null, "Description must be 10–4,000 characters.");
        if (input.Location?.Trim().Length > 200) return new(null, "Location must be 200 characters or fewer.");
        if (input.StartsAt <= DateTimeOffset.UtcNow.AddMinutes(-5)) return new(null, "Choose a future start time.");
        if (input.EndsAt.HasValue && input.EndsAt <= input.StartsAt) return new(null, "End time must be after start time.");
        if (input.Capacity is < 1 or > 100000) return new(null, "Capacity must be between 1 and 100,000 or left blank.");
        CampusEvent item;
        var wasPublished = false;
        if (id.HasValue)
        {
            var existing = await db.CampusEvents.SingleOrDefaultAsync(x => x.CampusEventId == id, ct);
            if (existing is null) return new(null, "Event not found.", NotFound: true);
            item = existing;
            wasPublished = existing.IsPublished;
        }
        else { item = new CampusEvent { OrganizerUserId = userId }; db.CampusEvents.Add(item); }
        item.Title = title!; item.Description = description!; item.Location = Clean(input.Location);
        item.StartsAt = input.StartsAt.UtcDateTime; item.EndsAt = input.EndsAt?.UtcDateTime;
        item.Capacity = input.Capacity; item.IsPublished = input.IsPublished;
        await db.SaveChangesAsync(ct);
        if (input.IsPublished && !wasPublished)
        {
            var recipients = await db.StudentVerifications.AsNoTracking()
                .Where(x => x.Status == StudentVerificationStatus.Approved && x.UserId != userId)
                .Select(x => x.UserId).Distinct().ToListAsync(ct);
            foreach (var recipient in recipients)
                notifications.Add(recipient, UserNotificationType.CampusEvent, "New campus event",
                    $"{item.Title} is now open for registration.", $"/events/{item.CampusEventId}");
            await db.SaveChangesAsync(ct);
        }
        return await GetAsync(item.CampusEventId, userId, true, ct);
    }
    public async Task<CampusEventResult> RegisterAsync(int id, string userId, CancellationToken ct = default)
    {
        if (!await db.StudentVerifications.AnyAsync(x => x.UserId == userId && x.Status == StudentVerificationStatus.Approved, ct))
            return new(null, "Verified student status is required to register.", Forbidden: true);
        var item = await db.CampusEvents.Include(x => x.Registrations).SingleOrDefaultAsync(x => x.CampusEventId == id && x.IsPublished, ct);
        if (item is null) return new(null, "Event not found.", NotFound: true);
        if (item.StartsAt <= DateTime.UtcNow) return new(null, "Registration is closed because this event has started.");
        var registration = item.Registrations.SingleOrDefault(x => x.StudentUserId == userId);
        if (registration is not null && !registration.IsCancelled) return await GetAsync(id, userId, false, ct);
        if (item.Capacity.HasValue && item.Registrations.Count(x => !x.IsCancelled) >= item.Capacity.Value)
            return new(null, "This event has reached its registration limit.");
        if (registration is null) item.Registrations.Add(new CampusEventRegistration { StudentUserId = userId });
        else registration.IsCancelled = false;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, userId, false, ct);
    }
    public async Task<CampusEventResult> CancelRegistrationAsync(int id, string userId, CancellationToken ct = default)
    {
        var registration = await db.CampusEventRegistrations.SingleOrDefaultAsync(x => x.CampusEventId == id && x.StudentUserId == userId && !x.IsCancelled, ct);
        if (registration is null) return new(null, "Your registration was not found.", NotFound: true);
        registration.IsCancelled = true;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, userId, false, ct);
    }
    public async Task<CampusEventResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var item = await db.CampusEvents.SingleOrDefaultAsync(x => x.CampusEventId == id, ct);
        if (item is null) return new(null, "Event not found.", NotFound: true);
        db.CampusEvents.Remove(item); await db.SaveChangesAsync(ct);
        return new(new(id, item.Title, item.Description, item.Location, item.StartsAt, item.EndsAt, item.Capacity, item.IsPublished, "", 0, false), null);
    }
    private async Task<IReadOnlyList<CampusEventItem>> Project(IQueryable<CampusEvent> query, string userId, CancellationToken ct) =>
        await (from e in query.OrderBy(x => x.StartsAt)
               join p in db.StudentProfiles.AsNoTracking() on e.OrganizerUserId equals p.UserId into profileGroup
               from profile in profileGroup.DefaultIfEmpty()
               select new CampusEventItem(e.CampusEventId, e.Title, e.Description, e.Location, e.StartsAt, e.EndsAt,
                   e.Capacity, e.IsPublished, profile == null ? "CampusConnect admin" : profile.FirstName + " " + profile.LastName,
                   e.Registrations.Count(r => !r.IsCancelled), e.Registrations.Any(r => r.StudentUserId == userId && !r.IsCancelled)))
            .ToListAsync(ct);
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
