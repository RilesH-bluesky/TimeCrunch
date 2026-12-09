using System.Diagnostics;
using System.Text;

namespace TimeCrunch.UiTesting;

public sealed class AppServer : IAsyncDisposable
{
    private readonly Process? _process;
    private readonly string? _databasePath;
    private readonly StringBuilder _log = new();

    public Uri BaseUrl { get; }

    private AppServer(Uri baseUrl, Process? process, string? databasePath)
    {
        BaseUrl = baseUrl;
        _process = process;
        _databasePath = databasePath;
    }

    public static async Task<AppServer> StartAsync(int port, string suiteName)
    {
        var external = Environment.GetEnvironmentVariable("TIMECRUNCH_BASE_URL");
        if (!string.IsNullOrWhiteSpace(external))
        {
            return new AppServer(new Uri(external.TrimEnd('/') + "/"), null, null);
        }

        var projectFile = FindProjectFile();
        var databasePath = Path.Combine(Path.GetTempPath(), $"timecrunch-{suiteName}-{Guid.NewGuid():N}.db");
        var baseUrl = new Uri($"http://127.0.0.1:{port}/");

        var start = new ProcessStartInfo("dotnet",
            $"run --project \"{projectFile}\" --no-build --no-launch-profile")
        {
            WorkingDirectory = Path.GetDirectoryName(projectFile)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        // Development is needed so the MudBlazor static assets are served from the build output.
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = baseUrl.ToString().TrimEnd('/');
        start.Environment["ConnectionStrings__DefaultConnection"] = $"Data Source={databasePath}";
        start.Environment["DOTNET_NOLOGO"] = "1";

        var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start 'dotnet run'.");
        var server = new AppServer(baseUrl, process, databasePath);
        process.OutputDataReceived += (_, e) => server.Append(e.Data);
        process.ErrorDataReceived += (_, e) => server.Append(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await server.WaitUntilReadyAsync(TimeSpan.FromSeconds(90));
        return server;
    }

    private void Append(string? line)
    {
        if (line is null) return;
        lock (_log) _log.AppendLine(line);
    }

    // Polls the login page (it needs no sign-in) until the app answers, instead of a fixed sleep.
    private async Task WaitUntilReadyAsync(TimeSpan timeout)
    {
        using var http = new HttpClient { BaseAddress = BaseUrl, Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            if (_process is { HasExited: true })
            {
                throw new InvalidOperationException($"The app exited during start-up.\n{Log}");
            }

            try
            {
                using var response = await http.GetAsync("login");
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }

            await Task.Delay(500);
        }

        throw new TimeoutException($"The app did not answer on {BaseUrl} within {timeout.TotalSeconds}s.\n{Log}");
    }

    public string Log
    {
        get { lock (_log) return _log.ToString(); }
    }

    // Walks up from the test's bin folder to the folder that holds TimeCrunch.csproj.
    private static string FindProjectFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "TimeCrunch.csproj");
            if (File.Exists(candidate)) return candidate;
        }

        throw new FileNotFoundException("Could not find TimeCrunch.csproj above " + AppContext.BaseDirectory);
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is not null)
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                    await _process.WaitForExitAsync();
                }
            }
            catch (InvalidOperationException) { }
            _process.Dispose();
        }

        if (_databasePath is not null)
        {
            foreach (var file in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
            {
                try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
