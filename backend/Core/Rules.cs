using System.Text.RegularExpressions;
namespace Core;

public record Reading(string MeterId, DateTimeOffset Time, double Liters);

public static class Rules
{
    public static bool IsValid(Reading? r, string topic, DateTimeOffset now) =>
        r is { MeterId: not null }
        && Regex.IsMatch(r.MeterId, @"\A[A-Za-z0-9-]{1,20}\z")
        && topic == $"meters/{r.MeterId}"
        && r.Time > DateTimeOffset.UnixEpoch && r.Time <= now.AddMinutes(5)
        && r.Liters is >= 0 and <= 100;

    // Lækage: vand løber i hver af de seneste `window` målinger
    public static bool IsLeak(IEnumerable<Reading> readings, int window)
    {
        var latest = readings.OrderByDescending(r => r.Time).Take(window).ToList();
        return window > 0 && latest.Count == window && latest.All(r => r.Liters > 0);
    }
}
