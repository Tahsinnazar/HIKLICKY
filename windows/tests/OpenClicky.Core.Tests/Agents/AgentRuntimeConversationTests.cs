using System.Net;
using System.Text;
using HiKlickey.Core.Agents;

namespace HiKlickey.Core.Tests.Agents;

public class AgentRuntimeConversationTests
{
    [Fact]
    public void ChoosesThePersonsAgentThenTheChiefThenTheFirst()
    {
        var bots = new[]
        {
            new AgentRuntimeBot("first", "First", "t1", false, false),
            new AgentRuntimeBot("chief", "Chief", "t2", false, true),
            new AgentRuntimeBot("own", "Own", "t3", true, false),
        };
        Assert.Equal("own", AgentRuntimeConversation.ChooseBot(bots)?.Id);
        Assert.Equal("chief", AgentRuntimeConversation.ChooseBot(bots[..2])?.Id);
        Assert.Equal("first", AgentRuntimeConversation.ChooseBot(bots[..1])?.Id);
        Assert.Null(AgentRuntimeConversation.ChooseBot([]));
    }

    [Fact]
    public void ReadsTheAgentListAndSkipsAnIdTheRouteWouldRefuse()
    {
        var listed = AgentRuntimeConversation.BotsFromJson("""
            {"bots":[
              {"id":"chief-1","name":"Chief","threadId":"thread-1","chiefOfStaff":true},
              {"id":"bad id","name":"No"},
              {"id":"own-1","name":"Mine","threadId":"thread-2","defaultBot":{}}
            ]}
            """);
        Assert.Null(listed.Failure);
        Assert.Equal(2, listed.Bots.Count);
        Assert.Equal("chief-1", listed.Bots[0].Id);
        Assert.True(listed.Bots[0].IsChief);
        Assert.True(listed.Bots[1].IsDefault);
    }

    [Fact]
    public void A202NamesTheAcceptedMessage()
    {
        var accepted = AgentRuntimeConversation.AcceptedFrom(202, """{"ok":true,"threadId":"thread-1","message":{"id":"m-user","role":"user","text":"hi"}}""");
        Assert.True(accepted.Accepted);
        Assert.Equal("thread-1", accepted.ThreadId);
        Assert.Equal("m-user", accepted.MessageId);
        Assert.Null(accepted.Failure);
    }

    [Fact]
    public void ARefusalKeepsTheServersReason()
    {
        var refused = AgentRuntimeConversation.AcceptedFrom(409, """{"error":"spend cap reached","code":"spend_cap"}""");
        Assert.False(refused.Accepted);
        Assert.Equal("spend cap reached", refused.Failure);
    }

    [Fact]
    public void ReplyIsTheBotTextAfterThisSend()
    {
        const string page = """
            {"messages":[
              {"id":"old","role":"bot","kind":"text","text":"earlier"},
              {"id":"m-user","role":"user","kind":"text","text":"hi"},
              {"id":"m-work","role":"bot","kind":"activity","text":"working"},
              {"id":"m-reply","role":"bot","kind":"text","text":"pong"}
            ]}
            """;
        Assert.Null(AgentRuntimeConversation.ReplyAfter("""{"messages":[{"id":"old","role":"bot","kind":"text","text":"earlier"}]}""", "m-user"));
        var reply = AgentRuntimeConversation.ReplyAfter(page, "m-user");
        Assert.Equal("m-reply", reply?.MessageId);
        Assert.Equal("pong", reply?.Text);
        Assert.Equal("m-reply", AgentRuntimeConversation.LastMessageId(page));
    }

    [Fact]
    public void TheInstructionKeepsTheWordsAndNamesOnlyAnOwnedImage()
    {
        const string path = @"C:\HiKlickey\agent-runtime\attachments\550e8400-e29b-41d4-a716-446655440000.jpg";
        var instruction = AgentRuntimeConversation.ComposeInstruction(
            "what is this error?",
            path,
            "Screenshot of the user's screen (1280×720 px). The pointer is at (10, 20) from the top-left.");
        Assert.StartsWith("what is this error?", instruction);
        Assert.Contains("<attached-image path=\"" + path + "\" name=\"screen.jpg\" />", instruction);
        Assert.Equal("what is this error?", AgentRuntimeConversation.ComposeInstruction("what is this error?", @"C:\temp\not-an-upload.jpg", "ignored"));
        Assert.Equal("what is this error?", AgentRuntimeConversation.ComposeInstruction("what is this error?", "550e8400-e29b-41d4-a716-446655440000.jpg\" onclick", "ignored"));
    }

    [Fact]
    public void APathWithAnAmpersandIsEscapedTheWayTheServerDecodesIt()
    {
        const string path = @"D:\data\a&b\550e8400-e29b-41d4-a716-446655440000.png";
        var instruction = AgentRuntimeConversation.ComposeInstruction("look", path, null);
        Assert.Contains("path=\"D:\\data\\a&amp;b\\550e8400-e29b-41d4-a716-446655440000.png\"", instruction);
        Assert.DoesNotContain("\n\n\n", instruction);
    }

    [Fact]
    public void TheScreenNoteIsOneLine()
    {
        var note = AgentRuntimeConversation.ScreenNote(1280, 720, 4, 9, "Title\r\nwith a break", "Code");
        Assert.DoesNotContain("\n", note);
        Assert.Contains("1280×720", note);
        Assert.Contains("(4, 9)", note);
        Assert.Contains("\"Title with a break\" (Code)", note);
        Assert.Equal(
            "Screenshot of the user's screen (800×600 px). The pointer is at (1, 2) from the top-left.",
            AgentRuntimeConversation.ScreenNote(800, 600, 1, 2, "  ", null));
    }

    [Fact]
    public void ASavedScreenshotIsThePathTheRuntimeNamed()
    {
        var saved = AgentRuntimeConversation.UploadFrom(201, """{"path":"C:\\attachments\\550e8400-e29b-41d4-a716-446655440000.jpg","mime":"image/jpeg","bytes":3}""");
        Assert.True(saved.Saved);
        Assert.EndsWith("550e8400-e29b-41d4-a716-446655440000.jpg", saved.Path);
        var refused = AgentRuntimeConversation.UploadFrom(413, """{"error":"image exceeds 10485760 bytes"}""");
        Assert.False(refused.Saved);
        Assert.Equal("image exceeds 10485760 bytes", refused.Failure);
        Assert.False(AgentRuntimeConversation.UploadFrom(201, """{"path":"C:\\attachments\\notes.txt"}""").Saved);
    }

    [Fact]
    public async Task AnEmptyOrOddImageIsNotPosted()
    {
        var empty = await AgentRuntimeConversation.UploadImageAsync(null!, new Uri("http://127.0.0.1/"), [], "image/jpeg", CancellationToken.None);
        Assert.Equal("the screenshot was empty", empty.Failure);
        var odd = await AgentRuntimeConversation.UploadImageAsync(null!, new Uri("http://127.0.0.1/"), [1], "text/plain", CancellationToken.None);
        Assert.Equal("the screenshot is not an image the runtime stores", odd.Failure);
    }

    [Fact]
    public async Task LoopbackUploadPostsTheJpegBytes()
    {
        using var listener = new HttpListener();
        var port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        string? path = null;
        string? contentType = null;
        byte[]? posted = null;
        var serving = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            path = context.Request.Url?.AbsolutePath;
            contentType = context.Request.ContentType;
            var body = new MemoryStream();
            if (context.Request.HasEntityBody) await context.Request.InputStream.CopyToAsync(body);
            posted = body.ToArray();
            var json = """{"path":"C:\\attachments\\550e8400-e29b-41d4-a716-446655440000.jpg","mime":"image/jpeg","bytes":3}""";
            var bytes = Encoding.UTF8.GetBytes(json);
            context.Response.StatusCode = 201;
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        });

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var uploaded = await AgentRuntimeConversation.UploadImageAsync(client, new Uri($"http://127.0.0.1:{port}/"), [1, 2, 3], "image/jpeg", CancellationToken.None);
            Assert.True(uploaded.Saved);
            Assert.Contains("550e8400-e29b-41d4-a716-446655440000.jpg", uploaded.Path);
            Assert.Equal("/api/attachments", path);
            Assert.Equal("image/jpeg", contentType);
            Assert.Equal(new byte[] { 1, 2, 3 }, posted);
        }
        finally
        {
            listener.Stop();
            await serving;
        }
    }

    [Fact]
    public async Task LoopbackSendReadsTheLaterReply()
    {
        using var listener = new HttpListener();
        var port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var serving = Task.Run(async () =>
        {
            for (var turn = 0; turn < 4; turn++)
            {
                var context = await listener.GetContextAsync();
                if (context.Request.HasEntityBody) await context.Request.InputStream.CopyToAsync(Stream.Null);
                var path = context.Request.Url?.AbsolutePath;
                string json = path switch
                {
                    "/api/bots" => """{"bots":[{"id":"chief-1","name":"Chief","threadId":"thread-1","chiefOfStaff":true}]}""",
                    "/api/bots/chief-1/messages" => """{"ok":true,"threadId":"thread-1","message":{"id":"m-user","role":"user","text":"ping"}}""",
                    "/api/threads/thread-1/messages" when turn == 1 => """{"messages":[{"id":"m-old","role":"bot","kind":"text","text":"before"}]}""",
                    "/api/threads/thread-1/messages" => """{"messages":[{"id":"m-old","role":"bot","kind":"text","text":"before"},{"id":"m-user","role":"user","kind":"text","text":"ping"},{"id":"m-reply","role":"bot","kind":"text","text":"pong"}]}""",
                    _ => """{"error":"no such route"}""",
                };
                var bytes = Encoding.UTF8.GetBytes(json);
                context.Response.StatusCode = path == "/api/bots/chief-1/messages" ? 202 : 200;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            }
        });

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var root = new Uri($"http://127.0.0.1:{port}/");
            var listed = await AgentRuntimeConversation.ListBotsAsync(client, root, CancellationToken.None);
            var bot = AgentRuntimeConversation.ChooseBot(listed.Bots);
            Assert.Equal("chief-1", bot?.Id);
            var before = await AgentRuntimeConversation.ReadMessagesAsync(client, root, bot!.Value.ThreadId!, CancellationToken.None);
            Assert.Equal("m-old", before.Page.LastMessageId);
            var sent = await AgentRuntimeConversation.SendAsync(client, root, bot.Value.Id, "ping", CancellationToken.None);
            Assert.True(sent.Accepted);
            var after = await AgentRuntimeConversation.ReadMessagesAsync(client, root, sent.ThreadId!, CancellationToken.None);
            Assert.Equal("pong", AgentRuntimeConversation.ReplyAfter(after.Body, sent.MessageId)?.Text);
        }
        finally
        {
            listener.Stop();
            await serving;
        }
    }

    private static int FreePort()
    {
        using var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((System.Net.IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        return port;
    }
}
