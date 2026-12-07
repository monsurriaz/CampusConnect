using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Facade.StudentProfiles;

public sealed class StudentProfileService(ApplicationDbContext dbContext) : IStudentProfileService
{
    public async Task<StudentProfileItem?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        return profile is null ? null : ToItem(profile);
    }

    public async Task<StudentProfileItem> SaveAsync(
        string userId,
        SaveStudentProfileInput input,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.StudentProfiles
            .SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = userId };
            dbContext.StudentProfiles.Add(profile);
        }

        profile.FirstName = input.FirstName.Trim();
        profile.LastName = input.LastName.Trim();
        profile.Department = Clean(input.Department);
        profile.Program = Clean(input.Program);
        profile.AcademicBatch = Clean(input.AcademicBatch);
        profile.Bio = Clean(input.Bio);
        profile.ProfileImageUrl = Clean(input.ProfileImageUrl);

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToItem(profile);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static StudentProfileItem ToItem(StudentProfile profile) => new(
        profile.UserId,
        profile.FirstName,
        profile.LastName,
        profile.Department,
        profile.Program,
        profile.AcademicBatch,
        profile.Bio,
        profile.ProfileImageUrl,
        profile.UpdatedAt);
}
