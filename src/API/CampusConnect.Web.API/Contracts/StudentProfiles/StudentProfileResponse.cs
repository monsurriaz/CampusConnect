namespace CampusConnect.Web.API.Contracts.StudentProfiles;

public sealed record StudentProfileResponse(
    string UserId,
    string FirstName,
    string LastName,
    string? Department,
    string? Program,
    string? AcademicBatch,
    string? Bio,
    string? ProfileImageUrl,
    DateTime? UpdatedAt);

public sealed record StudentProfileLookupResponse(bool Exists, StudentProfileResponse? Profile);
