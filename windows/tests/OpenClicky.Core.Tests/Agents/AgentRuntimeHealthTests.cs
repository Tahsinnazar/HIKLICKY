using System.Net;
using System.Net.Sockets;
using OpenClicky.Core.Agents;

namespace OpenClicky.Core.Tests.Agents;

public class AgentRuntimeHealthTests
{
    [Fact]
    public void HealthJsonNamesTheRuntime()
    {
        var health = AgentRuntimeHealth.FromJson("""{"app":"openmausbot","version":"0.1.204","pid":42}""");
        Assert.True(health.IsOpenMausBot);
        Assert.Equal("0.1.204", health.Version);
        Assert.Equal(42, health.ProcessId);
        Assert.Null(health.Failure);
    }

    [Fact]
    public void AnotherAppOnTheSamePortIsNotTheRuntime()
    {
        var health = AgentRuntimeHealth.FromJson("""{"app":"something-else","pid":1}""");
        Assert.False(health.IsOpenMausBot);
        Assert.Equal("something-else", health.App);
    }

    [Fact]
    public void ANonJsonBodyIsUnreachable()
    {
        var health = AgentRuntimeHealth.FromJson("<html>no</html>");
        Assert.False(health.IsOpenMausBot);
        Assert.Equal("health response was not JSON", health.Failure);
    }

    [Fact]
    public void ServeArgumentsStayOnLoopbackWithASeparateDataDirectory()
    {
        var arguments = AgentRuntimeEndpoints.ServeArguments(8799, @"C:\runtime-data");
        Assert.Equal(
            new[] { "--experimental-strip-types", "server/openmausbot.ts", "serve", "--port", "8799", "--data-dir", @"C:\runtime-data" },
            arguments);
    }

    [Fact]
    public void RootMustContainTheServerEntry()
    {
        var root = Directory.CreateTempSubdirectory("openclicky-runtime-");
        try
        {
            Assert.Null(AgentRuntimeEndpoints.FindRoot(root.FullName));
            var entry = Path.Combine(root.FullName, "server");
            Directory.CreateDirectory(entry);
            File.WriteAllText(Path.Combine(entry, "openmausbot.ts"), "// entry");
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
            var bytes = System.Text.Encoding.UTF8.GetBytes("""{"app":"openmausbot","pid":7}""");
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        });

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var health = await AgentRuntimeProbe.CheckAsync(client, new Uri($"http://127.0.0.1:{port}/"), CancellationToken.None);
            Assert.True(health.IsOpenMausBot);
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
        Assert.False(health.IsOpenMausBot);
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
