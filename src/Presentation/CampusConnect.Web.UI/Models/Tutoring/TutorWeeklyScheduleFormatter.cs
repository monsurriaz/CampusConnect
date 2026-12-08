namespace CampusConnect.Web.UI.Models.Tutoring;

public static class TutorWeeklyScheduleFormatter
{
    public static string Format(string? availability)
    {
        var entries = (availability ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split('=', 2))
            .Where(parts => parts.Length == 2 && parts[0].Length == 3 && parts[1].Length >= 5)
            .Select(parts => $"{parts[0]} {parts[1][..5]}")
            .ToArray();
        return entries.Length == 0 ? "Schedule not set" : string.Join(" · ", entries) + " (Dhaka time)";
    }
}
