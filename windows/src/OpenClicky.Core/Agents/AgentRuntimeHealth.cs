// The loopback contract the Windows host uses to see the integrated agent runtime.
// OpenKlickyBot answers GET /api/health with { app: "openKlickyBot", version?, pid } (server/routes/status.ts).
// Loopback callers may read that route without a session (server/request-auth.ts).

using System.Globalization;
using System.Text.Json;

namespace HiKlickey.Core.Agents;

/// <summary>What one health check found. <see cref="IsOpenKlickyBot"/> is the only "the runtime is ours" answer.</summary>
public readonly record struct AgentRuntimeHealth(bool IsOpenKlickyBot, string? App, string? Version, int? ProcessId, string? Failure)
{
    public static AgentRuntimeHealth Unreachable(string failure) => new(false, null, null, null, failure);

    /// <summary>Reads a health body. A non-JSON body or any other <c>app</c> is not this runtime.</summary>
    public static AgentRuntimeHealth FromJson(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var app = Text(root, "app");
            var version = Text(root, "version");
            int? processId = root.TryGetProperty("pid", out var pid) && pid.TryGetInt32(out var parsed) ? parsed : null;
            var isRuntime = AgentRuntimeEndpoints.IsRuntimeApp(app);
            return new AgentRuntimeHealth(isRuntime, app, version, processId,
                isRuntime ? null : "health response was not the OpenKlickyBot runtime");
        }
        catch (JsonException)
        {
            return Unreachable("health response was not JSON");
        }
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

/// <summary>Where the host looks for the runtime, and the command that serves it on loopback only.</summary>
public static class AgentRuntimeEndpoints
{
    public const string AppName = "openKlickyBot";
    /// <summary>The previous health name, still accepted so an older checkout is recognised.</summary>
    public const string LegacyAppName = "openmausbot";
    public const int DefaultPort = 8799;
    public const string EntryScript = "server/openKlickyBot.ts";
    public const string LegacyEntryScript = "server/openmausbot.ts";
    public const string RootEnvironmentVariable = "HiKlickey_AGENT_RUNTIME";

    public static bool IsRuntimeApp(string? app) =>
        string.Equals(app, AppName, StringComparison.Ordinal) || string.Equals(app, LegacyAppName, StringComparison.Ordinal);

    public static Uri DefaultBase => new($"http://127.0.0.1:{DefaultPort}/");

    /// <summary>Only the configured loopback origin may navigate the embedded top-level page or send Island commands.</summary>
    public static bool IsWorkspaceOrigin(Uri endpoint, string? address) =>
        endpoint.Scheme == Uri.UriSchemeHttp && endpoint.Host == "127.0.0.1" &&
        Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
        uri.Scheme == endpoint.Scheme && uri.Host == endpoint.Host && uri.Port == endpoint.Port &&
        uri.UserInfo.Length == 0;

    public static Uri Health(Uri baseUri)
    {
        var rooted = baseUri.AbsoluteUri.EndsWith('/') ? baseUri : new Uri(baseUri.AbsoluteUri + "/");
        return new Uri(rooted, "api/health");
    }

    /// <summary>In-repo copy of the team runtime, relative to the repository root.</summary>
    public const string BundledRelativePath = "apps/agent-runtime/openKlickyBot";
    /// <summary>The folder name used when the runtime was first copied into this repository.</summary>
    public const string LegacyBundledRelativePath = "apps/agent-runtime/openmausbot";

    /// <summary>An explicit root, then the copy in this repository, then a one-line path file.
    /// A path that has no <see cref="EntryScript"/> is ignored.</summary>
    public static string? ResolveRoot()
    {
        var pointer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HiKlickey", "agent-runtime-root.txt");
        var line = File.Exists(pointer) ? File.ReadLines(pointer).FirstOrDefault()?.Trim() : null;
        return SelectRoot(Environment.GetEnvironmentVariable(RootEnvironmentVariable), FindBundledRoot(AppContext.BaseDirectory), line);
    }

    /// <summary>Environment override, then the bundled tree, then the path file.</summary>
    public static string? SelectRoot(string? environmentRoot, string? bundledRoot, string? pointerLine) =>
        FindRoot(environmentRoot) ?? FindRoot(bundledRoot) ?? FindRoot(pointerLine);

    /// <summary>Walks up from <paramref name="startDirectory"/> to a checkout that contains <see cref="BundledRelativePath"/>.</summary>
    public static string? FindBundledRoot(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir is not null)
        {
            foreach (var folder in new[] { "openKlickyBot", "openmausbot" })
            {
                var candidate = Path.Combine(dir.FullName, "apps", "agent-runtime", folder);
                if (FindRoot(candidate) is { } found) return found;
            }
            dir = dir.Parent;
        }
        return null;
    }

    public static string? FindRoot(string? configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath)) return null;
        var full = Path.GetFullPath(configuredPath);
        return EntryScriptIn(full) is not null ? full : null;
    }

    /// <summary>The serve entry that exists in <paramref name="root"/>: the current name, then the previous one.</summary>
    public static string? EntryScriptIn(string root)
    {
        foreach (var script in new[] { EntryScript, LegacyEntryScript })
        {
            var entry = Path.Combine(root, script.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(entry)) return script;
        }
        return null;
    }

    /// <summary>The runtime's own data, separate from a standalone OpenKlickyBot profile.</summary>
    public static string DefaultDataDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HiKlickey", "agent-runtime");

    /// <summary><c>node --experimental-strip-types server/openKlickyBot.ts serve --port N --data-dir DIR</c>.</summary>
    public static IReadOnlyList<string> ServeArguments(int port, string dataDirectory) =>
        ServeArguments(port, dataDirectory, EntryScript);

    public static IReadOnlyList<string> ServeArguments(int port, string dataDirectory, string entryScript) =>
    [
        "--experimental-strip-types",
        entryScript,
        "serve",
        "--port",
        port.ToString(CultureInfo.InvariantCulture),
        "--data-dir",
        dataDirectory,
    ];
}

/// <summary>One GET of the health route. The caller owns the client and the time limit.</summary>
public static class AgentRuntimeProbe
{
    public static async Task<AgentRuntimeHealth> CheckAsync(HttpClient client, Uri baseUri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(AgentRuntimeEndpoints.Health(baseUri), cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return AgentRuntimeHealth.Unreachable($"HTTP {(int)response.StatusCode}");
            return AgentRuntimeHealth.FromJson(body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AgentRuntimeHealth.Unreachable("health check timed out");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException)
        {
            return AgentRuntimeHealth.Unreachable(error.Message);
        }
    }
}
