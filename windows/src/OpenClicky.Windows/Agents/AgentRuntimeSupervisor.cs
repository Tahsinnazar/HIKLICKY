// Starts the integrated agent runtime on loopback when the team workspace opens, and stops only the
// process this app started. A runtime that was already answering is left alone.

using System.Diagnostics;
using System.IO;
using HiKlickey.Core.Agents;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Providers;

namespace HiKlickey.Windows.Agents;

public sealed class AgentRuntimeSupervisor : IDisposable
{
    public static AgentRuntimeSupervisor Shared { get; } = new();

    private readonly SemaphoreSlim gate = new(1, 1);
    private Process? child;
    private bool disposed;

    public AgentRuntimeHealth Last { get; private set; } = AgentRuntimeHealth.Unreachable("not checked");

    public event Action? Changed;

    public async Task<AgentRuntimeHealth> EnsureAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (disposed) return Last;
            var health = await ProbeAsync(cancellationToken).ConfigureAwait(false);
            if (health.IsOpenKlickyBot) return Publish(health);
            if (child is { HasExited: false }) return Publish(health);

            var root = AgentRuntimeEndpoints.ResolveRoot();
            if (root is null) return Publish(AgentRuntimeHealth.Unreachable("no runtime root configured"));

            var data = AgentRuntimeEndpoints.DefaultDataDirectory();
            Directory.CreateDirectory(data);
            var start = new ProcessStartInfo
            {
                FileName = "node",
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            var entry = AgentRuntimeEndpoints.EntryScriptIn(root) ?? AgentRuntimeEndpoints.EntryScript;
            foreach (var argument in AgentRuntimeEndpoints.ServeArguments(AgentRuntimeEndpoints.DefaultPort, data, entry))
                start.ArgumentList.Add(argument);
            // Environment is a copy of this process's variables. The key is added there and is not logged.
            // The page in this app is a browser. The source server admits it only with this switch
            // (request-auth.ts). Pairing stays for phones and other computers. A packaged server ignores the switch.
            AgentRuntimeCredentials.HandLocalBrowserTrust(start.Environment);
            var openAIKeyReady = AgentRuntimeCredentials.HandOpenAIKey(start.Environment, ProviderRouter.CurrentCredentials().OpenAIKey);
            AppLog.Write(openAIKeyReady
                ? "agent runtime: an OpenAI key is available to the process"
                : "agent runtime: no OpenAI key in settings; the runtime will start without one");
            child = Process.Start(start);
            if (child is null) return Publish(AgentRuntimeHealth.Unreachable("the runtime process did not start"));
            AppLog.Write($"agent runtime: started pid {child.Id} from {root}");

            for (var attempt = 0; attempt < 40 && !cancellationToken.IsCancellationRequested; attempt++)
            {
                if (child.HasExited) return Publish(AgentRuntimeHealth.Unreachable($"runtime exited ({child.ExitCode})"));
                health = await ProbeAsync(cancellationToken).ConfigureAwait(false);
                if (health.IsOpenKlickyBot)
                {
                    if (!openAIKeyReady) await NoteLocalModelAsync(ProviderRouter.CurrentCredentials().GeminiKey, cancellationToken).ConfigureAwait(false);
                    return Publish(health);
                }
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken).ConfigureAwait(false);
            }
            return Publish(health);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception error)
        {
            return Publish(AgentRuntimeHealth.Unreachable(error.Message));
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task NoteLocalModelAsync(string? geminiKey, CancellationToken cancellationToken)
    {
        try
        {
            var note = await AgentRuntimeLocalModel.PrepareAsync(HttpClients.Shared, AgentRuntimeEndpoints.DefaultBase, geminiKey, cancellationToken).ConfigureAwait(false);
            AppLog.Write($"agent runtime: {note}");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception error)
        {
            AppLog.Write($"agent runtime: local model was not selected ({error.GetType().Name})");
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try
        {
            if (child is { HasExited: false })
            {
                child.Kill(entireProcessTree: true);
                AppLog.Write("agent runtime: stopped the process this app started");
            }
        }
        catch (Exception error)
        {
            AppLog.Write($"agent runtime: stop failed ({error.Message})");
        }
    }

    private static async Task<AgentRuntimeHealth> ProbeAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        return await AgentRuntimeProbe.CheckAsync(HttpClients.Shared, AgentRuntimeEndpoints.DefaultBase, timeout.Token).ConfigureAwait(false);
    }

    private AgentRuntimeHealth Publish(AgentRuntimeHealth health)
    {
        Last = health;
        Changed?.Invoke();
        return health;
    }
}
