namespace CampusConnect.Web.API.Contracts.Administration;

public sealed record AdminUserResponse(string UserId, string Email, string DisplayName, IReadOnlyList<string> Roles, bool IsSuspended, bool IsVerified);
public sealed record AdminUserActionRequest(bool Value);
public sealed record AdminUserRoleRequest(string Role, bool Value);
