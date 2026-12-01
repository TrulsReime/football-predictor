namespace FootballPredictor.Core.Domain;

public static class Weeks
{
    /// <summary>The Monday on or before the given date.</summary>
    public static DateOnly StartOf(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }
}
