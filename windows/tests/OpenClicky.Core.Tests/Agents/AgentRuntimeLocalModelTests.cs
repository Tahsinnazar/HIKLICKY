using System.Net;
using System.Text;
using HiKlickey.Core.Agents;

namespace HiKlickey.Core.Tests.Agents;

public class AgentRuntimeLocalModelTests
{
    [Fact]
    public void ChoosesAModelThatCanSeeAndUseTools()
    {
        var models = new[]
        {
            new AgentRuntimeLocalChatModel("plain", false, false),
            new AgentRuntimeLocalChatModel("tools", true, false),
            new AgentRuntimeLocalChatModel("both", true, true),
        };
        Assert.Equal("both", AgentRuntimeLocalModel.Choose(models)?.Name);
        Assert.Equal("tools", AgentRuntimeLocalModel.Choose(models[..2])?.Name);
        Assert.Equal("plain", AgentRuntimeLocalModel.Choose(models[..1])?.Name);
    }

    [Fact]
    public void ReadsAReadyOllamaAndIgnoresAnythingElse()
    {
        var models = AgentRuntimeLocalModel.ModelsFromOllamaStatus("""
            {"status":{"state":"ready","models":[
              {"name":"qwen3.5:4b","tools":true,"vision":true},
              {"name":"bad\nname"},
              {"name":"embed"}
            ]}}
            """);
        Assert.Equal(2, models.Count);
        Assert.Equal("qwen3.5:4b", models[0].Name);
        Assert.True(models[0].Tools);
        Assert.True(models[0].Vision);
        Assert.Empty(AgentRuntimeLocalModel.ModelsFromOllamaStatus("""{"status":{"state":"not-running","models":[]}}"""));
    }

    [Fact]
    public void AnAddedEngineKeepsItsIdIncludingWhenItWasAlreadyThere()
    {
        Assert.Equal("openai-compat-550e8400-e29b-41d4-a716-446655440000",
            AgentRuntimeLocalModel.InstanceIdFromAdd(201, """{"instanceId":"openai-compat-550e8400-e29b-41d4-a716-446655440000"}"""));
        const string already = """{"error":"\"Ollama\" at http://127.0.0.1:11434/v1 is already an engine (openai-compat-550e8400-e29b-41d4-a716-446655440000). Use that one; do not add it again."}""";
        Assert.Equal("openai-compat-550e8400-e29b-41d4-a716-446655440000", AgentRuntimeLocalModel.InstanceIdFromAdd(409, already));
        Assert.Null(AgentRuntimeLocalModel.InstanceIdFromAdd(400, """{"error":"no"}"""));
        Assert.Equal(0, AgentRuntimeLocalModel.EnginesFrom("""{"app":"openKlickyBot","engines":0}"""));
        Assert.Null(AgentRuntimeLocalModel.EnginesFrom("""{"error":"no"}"""));
    }

    [Fact]
    public void TheAgentListKeepsASelectedModel()
    {
        var listed = AgentRuntimeConversation.BotsFromJson("""
            {"bots":[{"id":"chief-1","name":"Chief","threadId":"thread-1","chiefOfStaff":true,"modelSelection":{"instanceId":"openai","model":"gpt-5"}}]}
            """);
        Assert.True(listed.Bots[0].HasModel);
        Assert.Equal("openai", listed.Bots[0].ModelInstanceId);
        Assert.Equal("gpt-5", listed.Bots[0].Model);
    }

    [Fact]
    public void ADesktopGeminiKeyIsUsedForTheAutomaticAgentOnly()
    {
        Assert.True(AgentRuntimeLocalModel.ShouldUseDesktopModel(new AgentRuntimeBot("chief-1", "Chief", "thread-1", false, true, "opencodeGo", "opencode/deepseek-v4.1-flash-free")));
        Assert.False(AgentRuntimeLocalModel.ShouldUseDesktopModel(new AgentRuntimeBot("chief-1", "Chief", "thread-1", false, true, "grokBuild", "auto")));
        Assert.Equal("openai-compat-550e8400-e29b-41d4-a716-446655440000", AgentRuntimeLocalModel.InstanceIdForUrl("""
            {"instances":[{"instanceId":"openai-compat-550e8400-e29b-41d4-a716-446655440000","url":"https://generativelanguage.googleapis.com/v1beta/openai"}]}
            """, AgentRuntimeLocalModel.GeminiOpenAiUrl));
        Assert.False(AgentRuntimeLocalModel.HasUserText("""{"messages":[{"role":"bot","kind":"options","text":"Hello"}]}"""));
        Assert.True(AgentRuntimeLocalModel.HasUserText("""{"messages":[{"role":"user","kind":"text","text":"ping"}]}"""));
    }

    [Fact]
    public async Task AGeminiKeyPointsTheAutomaticAgentAtTheDesktopModel()
    {
        using var listener = new HttpListener();
        var port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var posted = "";
        var patched = "";
        var serving = Task.Run(async () =>
        {
            for (var turn = 0; turn < 5; turn++)
            {
                var context = await listener.GetContextAsync();
                var path = context.Request.Url?.AbsolutePath;
                var method = context.Request.HttpMethod;
                if (method == "POST")
                {
                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    posted = await reader.ReadToEndAsync();
                }
                else if (method == "PATCH")
                {
                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    patched = await reader.ReadToEndAsync();
                }
                else if (context.Request.HasEntityBody)
                {
                    await context.Request.InputStream.CopyToAsync(Stream.Null);
                }
                var json = (method, path) switch
                {
                    ("GET", "/api/instances") => """{"instances":[]}""",
                    ("POST", "/api/instances/openai-compat") => """{"instanceId":"openai-compat-550e8400-e29b-41d4-a716-446655440000"}""",
                    ("GET", "/api/bots") => """{"bots":[{"id":"chief-1","name":"Chief","threadId":"thread-1","chiefOfStaff":true,"modelSelection":{"instanceId":"opencodeGo","model":"opencode/deepseek-v4.1-flash-free"}}]}""",
                    ("GET", "/api/threads/thread-1/messages") => """{"messages":[{"id":"m-hello","role":"bot","kind":"options","text":"Hello"}]}""",
                    _ => """{"ok":true}""",
                };
                var bytes = Encoding.UTF8.GetBytes(json);
                context.Response.StatusCode = path == "/api/instances/openai-compat" ? 201 : 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            }
        });

        string note;
        using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) })
            note = await AgentRuntimeLocalModel.PrepareAsync(client, new Uri($"http://127.0.0.1:{port}/"), "desktop-gemini-key", CancellationToken.None);
        listener.Stop();
        await serving;
        Assert.Equal("the team is using Gemini", note);
        Assert.Contains(AgentRuntimeLocalModel.GeminiOpenAiUrl, posted);
        Assert.Contains("gemini-3.8-flash", posted);
        Assert.Contains("desktop-gemini-key", posted);
        Assert.Contains("openai-compat-550e8400-e29b-41d4-a716-446655440000", patched);
        Assert.Contains("gemini-3.8-flash", patched);
    }

    [Fact]
    public async Task AnAvailableEngineIsLeftAlone()
    {
        var posts = await Serve("""{"app":"openKlickyBot","engines":1}""", "");
        Assert.Equal("an engine is already available", posts.Note);
        Assert.Equal(0, posts.Posts);
    }

    [Fact]
    public async Task NoEngineSelectsTheLocalModelOnTheUntouchedAgent()
    {
        var served = await Serve(
            """{"app":"openKlickyBot","engines":0}""",
            """{"bots":[{"id":"chief-1","name":"Chief","threadId":"thread-1","chiefOfStaff":true,"modelSelection":{"instanceId":"","model":""}}]}""",
            """{"status":{"state":"ready","models":[{"name":"qwen3.5:4b","tools":true,"vision":true}]}}""",
            """{"instanceId":"openai-compat-550e8400-e29b-41d4-a716-446655440000"}""");
        Assert.Equal("the team is using the local model qwen3.5:4b", served.Note);
        Assert.Equal(1, served.Posts);
        Assert.Contains("\"catalog\":\"ollama\"", served.Posted);
        Assert.Contains("qwen3.5:4b", served.Patched);
        Assert.Contains("openai-compat-550e8400-e29b-41d4-a716-446655440000", served.Patched);
    }

    private static async Task<(string Note, int Posts, string Posted, string Patched)> Serve(string engines, string bots, string ollama = "", string added = "")
    {
        using var listener = new HttpListener();
        var port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var posts = 0;
        var posted = "";
        var patched = "";
        var serving = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync(); }
                catch (HttpListenerException) { return; }
                catch (ObjectDisposedException) { return; }
                var path = context.Request.Url?.AbsolutePath;
                var method = context.Request.HttpMethod;
                string json = (method, path) switch
                {
                    ("GET", "/api/health/engines") => engines,
                    ("GET", "/api/bots") => bots,
                    ("GET", "/api/instances/ollama") => ollama,
                    ("POST", "/api/instances/openai-compat") => added,
                    _ => """{"ok":true}""",
                };
                if (method == "POST")
                {
                    posts++;
                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    posted = await reader.ReadToEndAsync();
                }
                else if (method == "PATCH")
                {
                    using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    patched = await reader.ReadToEndAsync();
                }
                else if (context.Request.HasEntityBody)
                {
                    await context.Request.InputStream.CopyToAsync(Stream.Null);
                }
                var bytes = Encoding.UTF8.GetBytes(json);
                context.Response.StatusCode = path == "/api/instances/openai-compat" ? 201 : 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
                if (method == "PATCH" || (method == "GET" && path == "/api/health/engines" && engines.Contains("\"engines\":1"))) return;
            }
        });

        string note;
        using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) })
            note = await AgentRuntimeLocalModel.PrepareAsync(client, new Uri($"http://127.0.0.1:{port}/"), CancellationToken.None);
        listener.Stop();
        await serving;
        return (note, posts, posted, patched);
    }

    private static int FreePort()
    {
        using var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        return port;
    }
}
