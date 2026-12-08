namespace CampusConnect.Web.UI.Models.Connections;

public sealed record StudentConnectionApiItem(int RequestId, string UserId, string Name, string? Department, string? Program, string? ProfileImageUrl, string State, bool IsIncoming);
public sealed record StudentConnectionMutationApiItem(bool Succeeded);
public sealed record ConnectionsPageViewModel(string? Search, IReadOnlyList<StudentConnectionApiItem> Results, IReadOnlyList<StudentConnectionApiItem> Incoming, IReadOnlyList<StudentConnectionApiItem> Connections, string? ErrorMessage, string? StatusMessage);
