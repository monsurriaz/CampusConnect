namespace CampusConnect.Web.UI.Models.Dashboard;

public sealed record WorkspaceIndicatorsViewModel(int UnreadMessages, int UnreadNotifications, bool IsAdministrator = false);
