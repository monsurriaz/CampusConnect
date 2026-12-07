using Microsoft.AspNetCore.Authorization;

namespace CampusConnect.Web.API.Authorization;

public sealed record PermissionRequirement(string PermissionName)
    : IAuthorizationRequirement;
