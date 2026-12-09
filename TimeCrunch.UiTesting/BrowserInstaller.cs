namespace TimeCrunch.UiTesting;


public static class BrowserInstaller
{
    private static readonly object Gate = new();
    private static bool _done;

    public static void EnsureChromium()
    {
        lock (Gate)
        {
            if (_done) return;

            var exitCode = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"Playwright browser install failed with exit code {exitCode}.");
            }
            _done = true;
        }
    }
}
