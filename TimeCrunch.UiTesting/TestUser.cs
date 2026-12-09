namespace TimeCrunch.UiTesting;


public sealed record TestUser(string Username, string Email, string Password)
{
  // Meets the app's rules: 8+ characters with an upper-case letter, a lower-case letter and a digit.
    public const string DefaultPassword = "Passw0rd!";

    public static TestUser Create(string hint = "user")
    {
        var name = $"{hint.ToLowerInvariant()}{Guid.NewGuid():N}"[..Math.Min(hint.Length + 10, 30)];
        return new TestUser(name, $"{name}@example.test", DefaultPassword);
    }

    // A username/email that no account uses yet, for change-username and change-email tests.
    public static string FreshName(string hint = "new") => $"{hint}{Guid.NewGuid():N}"[..Math.Min(hint.Length + 10, 30)];
}
