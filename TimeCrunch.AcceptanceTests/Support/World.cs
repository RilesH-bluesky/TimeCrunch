namespace TimeCrunch.AcceptanceTests.Support;

// 
// What one scenario knows: the people in it (Mia, Omar...) mapped to real, uniquely named
// accounts, and who is signed in. Reqnroll creates one per scenario (context injection),
// so no state can leak from one scenario to the next.
// 
public class World
{
    public Dictionary<string, TestUser> Users { get; } = new();

    // Accounts that actually exist in the app (registered through the UI).
    public HashSet<string> Registered { get; } = new();

    public string? SignedIn { get; set; }

    // Goal ids by name, recorded when a goal is opened (used by the privacy scenarios).
    public Dictionary<string, int> GoalIds { get; } = new();

    // Journal entry ids by title, recorded when an entry is written in a Given step.
    public Dictionary<string, int> JournalIds { get; } = new();

    // The previous value of something a scenario changed (e.g. the old password).
    public Dictionary<string, string> Before { get; } = new();

    public TestUser User(string name)
    {
        if (!Users.TryGetValue(name, out var user))
        {
            user = TestUser.Create(name);
            Users[name] = user;
        }
        return user;
    }
}

// Turns "today", "tomorrow", "in 3 days" into dates relative to the real calendar.
public static class Days
{
    public const string Pattern = @"yesterday|today|tomorrow|in \d+ days?";

    public static DateOnly Parse(string text)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        text = text.Trim();
        if (text == "yesterday") return today.AddDays(-1);
        if (text == "today") return today;
        if (text == "tomorrow") return today.AddDays(1);

        var match = Regex.Match(text, @"^in (\d+) days?$");
        if (match.Success) return today.AddDays(int.Parse(match.Groups[1].Value));

        throw new ArgumentException($"Unknown relative day '{text}'.");
    }
}
