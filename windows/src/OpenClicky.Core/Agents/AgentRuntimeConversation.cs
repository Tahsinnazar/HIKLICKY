// Hands one typed instruction to the integrated team runtime and reads the bot's later text reply.
// POST /api/bots/:id/messages answers 202 { ok, threadId?, message? } (server/routes/bot-messages.ts).
// POST /api/attachments takes the raw screenshot and answers 201 { path, mime, bytes } (server/routes/threads.ts).
// GET /api/bots?messages=0 lists the agents. GET /api/threads/:id/messages is the conversation tail,
// oldest first (server/host/message-pages.ts). Loopback without a browser Origin is the owner when
// the server was started from source, which is how this host launches it.

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace HiKlickey.Core.Agents;

public readonly record struct AgentRuntimeBot(
    string Id, string? Name, string? ThreadId, bool IsDefault, bool IsChief, string? ModelInstanceId = null, string? Model = null)
{
    public bool HasModel => !string.IsNullOrWhiteSpace(ModelInstanceId) && !string.IsNullOrWhiteSpace(Model);
}

public readonly record struct AgentRuntimeBotList(IReadOnlyList<AgentRuntimeBot> Bots, string? Failure);

public readonly record struct AgentRuntimeSendResult(bool Accepted, string? ThreadId, string? MessageId, string? Failure);

public readonly record struct AgentRuntimeMessagePage(string? LastMessageId, bool Read, string? Failure);

public readonly record struct AgentRuntimeReply(string MessageId, string Text);

public readonly record struct AgentRuntimeUpload(bool Saved, string? Path, string? Failure);

public static class AgentRuntimeConversation
{
    /// <summary>Must match <c>IMAGE_MAX_BYTES</c> in <c>server/attachments.ts</c>. A larger body is refused.</summary>
    public const int ImageByteLimit = 10 * 1024 * 1024;

    private static readonly System.Text.RegularExpressions.Regex OwnedImageName = new(
        @"^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}\.(png|jpg|gif|webp)$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    /// <summary>The person's own agent when the server marks one, otherwise the chief, otherwise the first.</summary>
    public static AgentRuntimeBot? ChooseBot(IReadOnlyList<AgentRuntimeBot> bots)
    {
        foreach (var bot in bots)
            if (bot.IsDefault) return bot;
        foreach (var bot in bots)
            if (bot.IsChief) return bot;
        return bots.Count > 0 ? bots[0] : null;
    }

    public static AgentRuntimeBotList BotsFromJson(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("bots", out var bots) || bots.ValueKind != JsonValueKind.Array)
                return new AgentRuntimeBotList([], "the runtime did not list its agents");
            var list = new List<AgentRuntimeBot>();
            foreach (var bot in bots.EnumerateArray())
            {
                var id = Text(bot, "id");
                if (string.IsNullOrWhiteSpace(id) || !IsBotId(id)) continue;
                var isDefault = bot.TryGetProperty("defaultBot", out var marker) && marker.ValueKind == JsonValueKind.Object;
                var isChief = bot.TryGetProperty("chiefOfStaff", out var chief) && chief.ValueKind == JsonValueKind.True;
                string? modelInstance = null;
                string? model = null;
                if (bot.TryGetProperty("modelSelection", out var selection) && selection.ValueKind == JsonValueKind.Object)
                {
                    modelInstance = Text(selection, "instanceId");
                    model = Text(selection, "model");
                }
                list.Add(new AgentRuntimeBot(id, Text(bot, "name"), Text(bot, "threadId"), isDefault, isChief, modelInstance, model));
            }
            return new AgentRuntimeBotList(list, null);
        }
        catch (JsonException)
        {
            return new AgentRuntimeBotList([], "the agent list was not JSON");
        }
    }

    public static AgentRuntimeSendResult AcceptedFrom(int statusCode, string body)
    {
        if (statusCode != 202) return new AgentRuntimeSendResult(false, null, null, ErrorText(body) ?? $"the team refused the message (HTTP {statusCode})");
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var ok = root.TryGetProperty("ok", out var flag) && flag.ValueKind == JsonValueKind.True;
            if (!ok) return new AgentRuntimeSendResult(false, null, null, "the team did not accept the message");
            string? messageId = null;
            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object)
                messageId = Text(message, "id");
            return new AgentRuntimeSendResult(true, Text(root, "threadId"), messageId, null);
        }
        catch (JsonException)
        {
            return new AgentRuntimeSendResult(false, null, null, "the team reply was not JSON");
        }
    }

    /// <summary>The first bot text that follows <paramref name="afterMessageId"/>. An earlier reply is left alone.</summary>
    public static AgentRuntimeReply? ReplyAfter(string json, string? afterMessageId)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("messages", out var messages) || messages.ValueKind != JsonValueKind.Array)
                return null;
            var passed = afterMessageId is null;
            foreach (var message in messages.EnumerateArray())
            {
                var id = Text(message, "id");
                if (!passed)
                {
                    if (id == afterMessageId) passed = true;
                    continue;
                }
                if (!string.Equals(Text(message, "role"), "bot", StringComparison.Ordinal)) continue;
                var kind = Text(message, "kind");
                if (kind is not null && !string.Equals(kind, "text", StringComparison.Ordinal)) continue;
                var text = Text(message, "text");
                if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(id)) continue;
                return new AgentRuntimeReply(id, text);
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? LastMessageId(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("messages", out var messages) || messages.ValueKind != JsonValueKind.Array)
                return null;
            string? last = null;
            foreach (var message in messages.EnumerateArray())
                last = Text(message, "id") ?? last;
            return last;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task<AgentRuntimeBotList> ListBotsAsync(HttpClient client, Uri baseUri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(Route(baseUri, "api/bots?messages=0"), cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return new AgentRuntimeBotList([], ErrorText(body) ?? $"HTTP {(int)response.StatusCode}");
            return BotsFromJson(body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AgentRuntimeBotList([], "the agent list timed out");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return new AgentRuntimeBotList([], error.Message);
        }
    }

    /// <summary>
    /// The user's words, then a one-line screen note, then the workspace's image tag
    /// (<c>composeMessage</c> in <c>src/lib/composer-attachments.ts</c>). A path this server did not
    /// name as an owned image is left off, and the words go alone.
    /// </summary>
    public static string ComposeInstruction(string text, string? imagePath, string? screenNote)
    {
        var words = text.Trim();
        if (string.IsNullOrWhiteSpace(imagePath) || !IsOwnedImagePath(imagePath)) return words;
        var note = string.IsNullOrWhiteSpace(screenNote) ? null : screenNote.Trim();
        var tag = $"<attached-image path=\"{EscapeAttribute(imagePath)}\" name=\"screen.jpg\" />";
        return string.Join("\n\n", new[] { words, note, tag }.Where(part => !string.IsNullOrEmpty(part)));
    }

    /// <summary>Geometry and the front window, as one caption. Titles are untrusted screen text and stay in this sentence.</summary>
    public static string ScreenNote(int width, int height, int pointerX, int pointerY, string? windowTitle, string? appName)
    {
        var note = $"Screenshot of the user's screen ({Math.Max(width, 0)}×{Math.Max(height, 0)} px). The pointer is at ({pointerX}, {pointerY}) from the top-left.";
        var app = OneLine(appName, 80);
        var title = OneLine(windowTitle, 160);
        if (title is not null && app is not null) return note + $" The front window is \"{title}\" ({app}).";
        if (title is not null) return note + $" The front window is \"{title}\".";
        if (app is not null) return note + $" The front window is {app}.";
        return note;
    }

    public static AgentRuntimeUpload UploadFrom(int statusCode, string body)
    {
        if (statusCode != 201) return new AgentRuntimeUpload(false, null, ErrorText(body) ?? $"the runtime did not keep the screenshot (HTTP {statusCode})");
        try
        {
            using var document = JsonDocument.Parse(body);
            var path = Text(document.RootElement, "path");
            if (!IsOwnedImagePath(path)) return new AgentRuntimeUpload(false, null, "the runtime did not name the screenshot");
            return new AgentRuntimeUpload(true, path, null);
        }
        catch (JsonException)
        {
            return new AgentRuntimeUpload(false, null, "the screenshot reply was not JSON");
        }
    }

    /// <summary><c>POST /api/attachments</c> takes the raw image bytes (<c>server/routes/threads.ts</c>) and answers 201 <c>{ path, mime, bytes }</c>.</summary>
    public static async Task<AgentRuntimeUpload> UploadImageAsync(HttpClient client, Uri baseUri, byte[] image, string mediaType, CancellationToken cancellationToken)
    {
        if (image.Length == 0) return new AgentRuntimeUpload(false, null, "the screenshot was empty");
        if (image.Length > ImageByteLimit) return new AgentRuntimeUpload(false, null, "the screenshot is too large");
        if (mediaType is not ("image/jpeg" or "image/png" or "image/gif" or "image/webp"))
            return new AgentRuntimeUpload(false, null, "the screenshot is not an image the runtime stores");
        try
        {
            using var content = new ByteArrayContent(image);
            content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
            using var response = await client.PostAsync(Route(baseUri, "api/attachments"), content, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return UploadFrom((int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AgentRuntimeUpload(false, null, "sending the screenshot timed out");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return new AgentRuntimeUpload(false, null, error.Message);
        }
    }

    public static async Task<AgentRuntimeSendResult> SendAsync(HttpClient client, Uri baseUri, string botId, string text, CancellationToken cancellationToken)
    {
        if (!IsBotId(botId)) return new AgentRuntimeSendResult(false, null, null, "that agent id cannot be addressed");
        if (string.IsNullOrWhiteSpace(text)) return new AgentRuntimeSendResult(false, null, null, "there is nothing to send");
        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(new { text }), Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            using var response = await client.PostAsync(Route(baseUri, "api/bots/" + Uri.EscapeDataString(botId) + "/messages"), content, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return AcceptedFrom((int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AgentRuntimeSendResult(false, null, null, "sending to the team timed out");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return new AgentRuntimeSendResult(false, null, null, error.Message);
        }
    }

    public static async Task<(AgentRuntimeMessagePage Page, string Body)> ReadMessagesAsync(HttpClient client, Uri baseUri, string threadId, CancellationToken cancellationToken)
    {
        if (!IsBotId(threadId)) return (new AgentRuntimeMessagePage(null, false, "that conversation cannot be read"), "");
        try
        {
            using var response = await client.GetAsync(Route(baseUri, "api/threads/" + Uri.EscapeDataString(threadId) + "/messages?limit=40"), cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return (new AgentRuntimeMessagePage(null, false, ErrorText(body) ?? $"HTTP {(int)response.StatusCode}"), body);
            return (new AgentRuntimeMessagePage(LastMessageId(body), true, null), body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (new AgentRuntimeMessagePage(null, false, "reading the conversation timed out"), "");
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return (new AgentRuntimeMessagePage(null, false, error.Message), "");
        }
    }

    private static Uri Route(Uri baseUri, string path)
    {
        var rooted = baseUri.AbsoluteUri.EndsWith('/') ? baseUri : new Uri(baseUri.AbsoluteUri + "/");
        return new Uri(rooted, path);
    }

    private static bool IsBotId(string id) => id.Length > 0 && id.Length <= 200 && id.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');

    /// <summary>The file name the runtime writes: a UUID plus an image extension, anywhere under its attachments directory.</summary>
    private static bool IsOwnedImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 1024) return false;
        if (path.IndexOfAny(['"', '\r', '\n', '\0']) >= 0) return false;
        return OwnedImageName.IsMatch(Path.GetFileName(path));
    }

    /// <summary>The same escapes as <c>escapeAttribute</c>, so the server reads the path back unchanged.</summary>
    private static string EscapeAttribute(string value) =>
        value.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\t", "&#9;", StringComparison.Ordinal)
            .Replace("\r", "&#13;", StringComparison.Ordinal)
            .Replace("\n", "&#10;", StringComparison.Ordinal);

    private static string? OneLine(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var builder = new StringBuilder(Math.Min(value.Length, max));
        var pendingSpace = false;
        foreach (var character in value.Trim())
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }
            if (pendingSpace && builder.Length < max)
            {
                builder.Append(' ');
                pendingSpace = false;
            }
            if (builder.Length >= max) break;
            builder.Append(character);
        }
        var line = builder.ToString();
        return line.Length == 0 ? null : line;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? ErrorText(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return Text(document.RootElement, "error");
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
