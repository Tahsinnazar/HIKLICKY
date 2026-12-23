using System.Net;
using System.Net.Sockets;
using HiKlickey.Core.Agents;

namespace HiKlickey.Core.Tests.Agents;

public class AgentRuntimeHealthTests
{
    [Theory]
    [InlineData("http://127.0.0.1:8799/", true)]
    [InlineData("http://127.0.0.1:8799/chat?view=team", true)]
    [InlineData("https://127.0.0.1:8799/", false)]
    [InlineData("http://localhost:8799/", false)]
    [InlineData("http://127.0.0.1:8800/", false)]
    [InlineData("http://other@127.0.0.1:8799/", false)]
    [InlineData("http://127.0.0.1.example.com:8799/", false)]
    [InlineData("about:blank", false)]
    [InlineData("invalid", false)]
    public void WorkspaceNavigationAndMessagesRequireTheExactLoopbackOrigin(string address, bool allowed) =>
        Assert.Equal(allowed, AgentRuntimeEndpoints.IsWorkspaceOrigin(AgentRuntimeEndpoints.DefaultBase, address));

    [Fact]
    public void HealthJsonNamesTheRuntime()
    {
        var health = AgentRuntimeHealth.FromJson("""{"app":"openKlickyBot","version":"0.1.204","pid":42}""");
        Assert.True(health.IsOpenKlickyBot);
        Assert.Equal("0.1.204", health.Version);
        Assert.Equal(42, health.ProcessId);
        Assert.Null(health.Failure);
    }

    [Fact]
    public void ThePreviousHealthNameIsStillTheRuntime()
    {
        var health = AgentRuntimeHealth.FromJson("""{"app":"openmausbot","pid":3}""");
        Assert.True(health.IsOpenKlickyBot);
        Assert.Equal("openmausbot", health.App);
    }

    [Fact]
    public void AnotherAppOnTheSamePortIsNotTheRuntime()
    {
        var health = AgentRuntimeHealth.FromJson("""{"app":"something-else","pid":1}""");
        Assert.False(health.IsOpenKlickyBot);
        Assert.Equal("something-else", health.App);
    }

    [Fact]
    public void ANonJsonBodyIsUnreachable()
    {
        var health = AgentRuntimeHealth.FromJson("<html>no</html>");
        Assert.False(health.IsOpenKlickyBot);
        Assert.Equal("health response was not JSON", health.Failure);
    }

    [Fact]
    public void AnOpenAIKeyIsHandedOnlyWhenTheProcessDoesNotAlreadyHaveOne()
    {
        var environment = new Dictionary<string, string?>();
        Assert.False(AgentRuntimeCredentials.HandOpenAIKey(environment, null));
        Assert.False(AgentRuntimeCredentials.HandOpenAIKey(environment, "   "));
        Assert.False(environment.ContainsKey(AgentRuntimeCredentials.OpenAIEnvironmentVariable));

        Assert.True(AgentRuntimeCredentials.HandOpenAIKey(environment, " desktop-key "));
        Assert.Equal("desktop-key", environment[AgentRuntimeCredentials.OpenAIEnvironmentVariable]);

        Assert.True(AgentRuntimeCredentials.HandOpenAIKey(environment, "another-key"));
        Assert.Equal("desktop-key", environment[AgentRuntimeCredentials.OpenAIEnvironmentVariable]);
    }

    [Fact]
    public void TheDevelopmentServerTrustsThisComputersBrowserUnlessTheOperatorAlreadySetIt()
    {
        var environment = new Dictionary<string, string?>();
        AgentRuntimeCredentials.HandLocalBrowserTrust(environment);
        Assert.Equal("1", environment[AgentRuntimeCredentials.LocalBrowserTrustVariable]);

        environment[AgentRuntimeCredentials.LocalBrowserTrustVariable] = "0";
        AgentRuntimeCredentials.HandLocalBrowserTrust(environment);
        Assert.Equal("0", environment[AgentRuntimeCredentials.LocalBrowserTrustVariable]);
    }

    [Fact]
    public void ServeArgumentsStayOnLoopbackWithASeparateDataDirectory()
    {
        var arguments = AgentRuntimeEndpoints.ServeArguments(8799, @"C:\runtime-data");
        Assert.Equal(
            new[] { "--experimental-strip-types", "server/openKlickyBot.ts", "serve", "--port", "8799", "--data-dir", @"C:\runtime-data" },
            arguments);
    }

    [Fact]
    public void TheCheckoutCopyBeatsThePathFileAndTheEnvironmentBeatsBoth()
    {
        var checkout = Directory.CreateTempSubdirectory("HiKlickey-checkout-");
        var external = Directory.CreateTempSubdirectory("HiKlickey-external-");
        try
        {
            var bundled = Path.Combine(checkout.FullName, "apps", "agent-runtime", "openKlickyBot");
            WriteRuntime(bundled);
            WriteRuntime(external.FullName);
            Assert.Equal(bundled, AgentRuntimeEndpoints.SelectRoot(null, bundled, external.FullName));
            Assert.Equal(external.FullName, AgentRuntimeEndpoints.SelectRoot(external.FullName, bundled, external.FullName));
            Assert.Equal(external.FullName, AgentRuntimeEndpoints.SelectRoot("missing", "also-missing", external.FullName));
            Assert.Null(AgentRuntimeEndpoints.SelectRoot(null, null, null));
        }
        finally
        {
            checkout.Delete(recursive: true);
            external.Delete(recursive: true);
        }
    }

    [Fact]
    public void BundledRootIsFoundByWalkingUpFromTheBuildOutput()
    {
        var checkout = Directory.CreateTempSubdirectory("HiKlickey-walk-");
        try
        {
            var bundled = Path.Combine(checkout.FullName, "apps", "agent-runtime", "openKlickyBot");
            WriteRuntime(bundled);
            var nested = Path.Combine(checkout.FullName, "windows", "bin", "Debug");
            Directory.CreateDirectory(nested);
            Assert.Equal(bundled, AgentRuntimeEndpoints.FindBundledRoot(nested));
        }
        finally
        {
            checkout.Delete(recursive: true);
        }
    }

    [Fact]
    public void ThePreviousFolderAndEntryAreStillFound()
    {
        var checkout = Directory.CreateTempSubdirectory("HiKlickey-legacy-");
        try
        {
            var bundled = Path.Combine(checkout.FullName, "apps", "agent-runtime", "openmausbot");
            var entry = Path.Combine(bundled, "server");
            Directory.CreateDirectory(entry);
            File.WriteAllText(Path.Combine(entry, "openmausbot.ts"), "// entry");
            var nested = Path.Combine(checkout.FullName, "windows", "bin", "Debug");
            Directory.CreateDirectory(nested);
            Assert.Equal(bundled, AgentRuntimeEndpoints.FindBundledRoot(nested));
            Assert.Equal("server/openmausbot.ts", AgentRuntimeEndpoints.EntryScriptIn(bundled));
        }
        finally
        {
            checkout.Delete(recursive: true);
        }
    }

    private static void WriteRuntime(string root)
    {
        var entry = Path.Combine(root, "server");
        Directory.CreateDirectory(entry);
        File.WriteAllText(Path.Combine(entry, "openKlickyBot.ts"), "// entry");
    }

    [Fact]
    public void RootMustContainTheServerEntry()
    {
        var root = Directory.CreateTempSubdirectory("HiKlickey-runtime-");
        try
        {
            Assert.Null(AgentRuntimeEndpoints.FindRoot(root.FullName));
            var entry = Path.Combine(root.FullName, "server");
            Directory.CreateDirectory(entry);
            File.WriteAllText(Path.Combine(entry, "openKlickyBot.ts"), "// entry");
            Assert.Equal(root.FullName, AgentRuntimeEndpoints.FindRoot(root.FullName));
            Assert.Null(AgentRuntimeEndpoints.FindRoot(null));
            Assert.Null(AgentRuntimeEndpoints.FindRoot("   "));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ProbeReadsALoopbackHealthRoute()
    {
        using var listener = new HttpListener();
        var port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var serving = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            Assert.Equal("/api/health", context.Request.Url?.AbsolutePath);
            var bytes = System.Text.Encoding.UTF8.GetBytes("""{"app":"openKlickyBot","pid":7}""");
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        });

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var health = await AgentRuntimeProbe.CheckAsync(client, new Uri($"http://127.0.0.1:{port}/"), CancellationToken.None);
            Assert.True(health.IsOpenKlickyBot);
            Assert.Equal(7, health.ProcessId);
        }
        finally
        {
            listener.Stop();
            await serving;
        }
    }

    [Fact]
    public async Task ProbeReportsAClosedPort()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var health = await AgentRuntimeProbe.CheckAsync(client, new Uri($"http://127.0.0.1:{FreePort()}/"), CancellationToken.None);
        Assert.False(health.IsOpenKlickyBot);
        Assert.False(string.IsNullOrWhiteSpace(health.Failure));
    }

    private static int FreePort()
    {
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        return port;
    }
}
