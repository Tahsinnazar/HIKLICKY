// The loopback contract the Windows host uses to see the integrated agent runtime.
// OpenMausBot answers GET /api/health with { app: "openmausbot", version?, pid } (server/routes/status.ts).
// Loopback callers may read that route without a session (server/request-auth.ts).

using System.Globalization;
using System.Text.Json;

namespace OpenClicky.Core.Agents;

/// <summary>What one health check found. <see cref="IsOpenMausBot"/> is the only "the runtime is ours" answer.</summary>
public readonly record struct AgentRuntimeHealth(bool IsOpenMausBot, string? App, string? Version, int? ProcessId, string? Failure)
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
            var isRuntime = string.Equals(app, AgentRuntimeEndpoints.AppName, StringComparison.Ordinal);
            return new AgentRuntimeHealth(isRuntime, app, version, processId,
                isRuntime ? null : "health response was not the OpenMausBot runtime");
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
    public const string AppName = "openmausbot";
    public const int DefaultPort = 8799;
    public const string EntryScript = "server/openmausbot.ts";
    public const string RootEnvironmentVariable = "OPENCLICKY_AGENT_RUNTIME";

    public static Uri DefaultBase => new($"http://127.0.0.1:{DefaultPort}/");

    public static Uri Health(Uri baseUri)
    {
        var rooted = baseUri.AbsoluteUri.EndsWith('/') ? baseUri : new Uri(baseUri.AbsoluteUri + "/");
        return new Uri(rooted, "api/health");
    }

    /// <summary>A directory that contains <see cref="EntryScript"/>, or null. An external checkout is accepted only when named.</summary>
    /// <summary>The configured root, then a one-line path file under the app's data folder. A path that has no
    /// <see cref="EntryScript"/> is ignored.</summary>
    public static string? ResolveRoot()
    {
        var configured = FindRoot(Environment.GetEnvironmentVariable(RootEnvironmentVariable));
        if (configured is not null) return configured;
        var pointer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenClicky", "agent-runtime-root.txt");
        if (!File.Exists(pointer)) return null;
        var line = File.ReadLines(pointer).FirstOrDefault()?.Trim();
        return FindRoot(line);
    }

    public static string? FindRoot(string? configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath)) return null;
        var full = Path.GetFullPath(configuredPath);
        var entry = Path.Combine(full, EntryScript.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(entry) ? full : null;
    }

    /// <summary>The runtime's own data, separate from a standalone OpenMausBot profile.</summary>
    public static string DefaultDataDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenClicky", "agent-runtime");

    /// <summary><c>node --experimental-strip-types server/openmausbot.ts serve --port N --data-dir DIR</c>.</summary>
    public static IReadOnlyList<string> ServeArguments(int port, string dataDirectory) =>
    [
        "--experimental-strip-types",
        EntryScript,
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
