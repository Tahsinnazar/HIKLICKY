// When the runtime this host started has no OpenAI key, use the Gemini key already saved in the
// desktop settings. The model id is the desktop's own Gemini default. The OpenAI-compatible base
// is https://generativelanguage.googleapis.com/v1beta/openai, checked with that key on 2026-12-17.
// The key is sent only to the loopback runtime and is never logged. A conversation that already
// has a person's message, or a model other than the runtime's automatic OpenCode pick, is left alone.
// With no Gemini key either, and with no engine available, Ollama on this computer is the fallback.
// POST /api/instances/openai-compat adds the server (server/openai-compat-endpoints.ts). The key
// "ollama" is the driver's placeholder, not a secret (server/drivers/ollama.ts).

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HiKlickey.Core.Providers;

namespace HiKlickey.Core.Agents;

public readonly record struct AgentRuntimeLocalChatModel(string Name, bool Tools, bool Vision);

public static class AgentRuntimeLocalModel
{
    public const string OllamaOpenAiUrl = "http://127.0.0.1:11434/v1";
    public const string GeminiOpenAiUrl = "https://generativelanguage.googleapis.com/v1beta/openai";
    private const string PlaceholderKey = "ollama";
    private static readonly Regex AddedInstanceId = new(@"\(openai-compat-[0-9a-fA-F-]{36}\)", RegexOptions.CultureInvariant);

    /// <summary>A model that can call tools and see images, otherwise one that can call tools, otherwise the first.</summary>
    public static AgentRuntimeLocalChatModel? Choose(IReadOnlyList<AgentRuntimeLocalChatModel> models)
    {
        foreach (var model in models)
            if (model.Tools && model.Vision) return model;
        foreach (var model in models)
            if (model.Tools) return model;
        return models.Count > 0 ? models[0] : null;
    }

    public static IReadOnlyList<AgentRuntimeLocalChatModel> ModelsFromOllamaStatus(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Object)
                return [];
            if (!string.Equals(Text(status, "state"), "ready", StringComparison.Ordinal)) return [];
            if (!status.TryGetProperty("models", out var models) || models.ValueKind != JsonValueKind.Array) return [];
            var list = new List<AgentRuntimeLocalChatModel>();
            foreach (var model in models.EnumerateArray())
            {
                var name = Text(model, "name");
                if (!IsModelName(name)) continue;
                list.Add(new AgentRuntimeLocalChatModel(name!, Flag(model, "tools"), Flag(model, "vision")));
            }
            return list;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static int? EnginesFrom(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("engines", out var engines) || !engines.TryGetInt32(out var count)) return null;
            return count < 0 ? null : count;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The id from a 201, or the id named in a 409 that says this address is already an engine.</summary>
    public static string? InstanceIdFromAdd(int statusCode, string body)
    {
        if (statusCode == 201)
        {
            var id = TextIn(body, "instanceId");
            return IsInstanceId(id) ? id : null;
        }
        if (statusCode != 409) return null;
        var match = AddedInstanceId.Match(body);
        if (!match.Success) return null;
        var existing = match.Value[1..^1];
        return IsInstanceId(existing) ? existing : null;
    }

    public static Task<string> PrepareAsync(HttpClient client, Uri baseUri, CancellationToken cancellationToken) =>
        PrepareAsync(client, baseUri, geminiKey: null, cancellationToken);

    /// <summary>An automatic OpenCode pick, or no model at all, can take the desktop's Gemini key. Any other choice stays.</summary>
    public static bool ShouldUseDesktopModel(AgentRuntimeBot bot) =>
        !bot.HasModel || string.Equals(bot.ModelInstanceId, "opencodeGo", StringComparison.Ordinal);

    public static string? InstanceIdForUrl(string json, string url)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("instances", out var instances) || instances.ValueKind != JsonValueKind.Array)
                return null;
            foreach (var instance in instances.EnumerateArray())
            {
                var id = Text(instance, "instanceId");
                var found = Text(instance, "url");
                if (IsInstanceId(id) && string.Equals(found?.TrimEnd('/'), url.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                    return id;
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool HasUserText(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("messages", out var messages) || messages.ValueKind != JsonValueKind.Array)
                return false;
            foreach (var message in messages.EnumerateArray())
            {
                if (!string.Equals(Text(message, "role"), "user", StringComparison.Ordinal)) continue;
                if (!string.IsNullOrWhiteSpace(Text(message, "text"))) return true;
            }
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static async Task<string> PrepareAsync(HttpClient client, Uri baseUri, string? geminiKey, CancellationToken cancellationToken)
    {
        var model = AnswerSource.Gemini.DefaultModel();
        if (!string.IsNullOrWhiteSpace(geminiKey) && !string.IsNullOrWhiteSpace(model))
            return await PrepareGeminiAsync(client, baseUri, geminiKey.Trim(), model, cancellationToken).ConfigureAwait(false);
        return await PrepareOllamaAsync(client, baseUri, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<string> PrepareGeminiAsync(HttpClient client, Uri baseUri, string geminiKey, string model, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        var token = timeout.Token;
        try
        {
            var existing = InstanceIdForUrl(await GetAsync(client, baseUri, "api/instances", token).ConfigureAwait(false), GeminiOpenAiUrl);
            var instanceId = existing;
            if (instanceId is null)
            {
                var added = await PostJsonAsync(client, baseUri, "api/instances/openai-compat", GeminiBody(geminiKey, model), token).ConfigureAwait(false);
                instanceId = InstanceIdFromAdd(added.Status, added.Body);
            }
            if (instanceId is null) return "Gemini was not added";

            var listed = await AgentRuntimeConversation.ListBotsAsync(client, baseUri, token).ConfigureAwait(false);
            if (listed.Failure is not null) return "could not list the team";
            var bot = AgentRuntimeConversation.ChooseBot(listed.Bots);
            if (bot is null) return "Gemini is available";
            if (string.Equals(bot.Value.ModelInstanceId, instanceId, StringComparison.Ordinal) && string.Equals(bot.Value.Model, model, StringComparison.Ordinal))
                return "the team is already using Gemini";
            if (!ShouldUseDesktopModel(bot.Value)) return "the team already has a model selected";
            if (bot.Value.ThreadId is { } threadId)
            {
                var page = await AgentRuntimeConversation.ReadMessagesAsync(client, baseUri, threadId, token).ConfigureAwait(false);
                if (!page.Page.Read) return "could not read the team conversation";
                if (HasUserText(page.Body)) return "the team already has a conversation";
            }

            var selected = await PatchJsonAsync(client, baseUri, "api/bots/" + Uri.EscapeDataString(bot.Value.Id), SelectBody(instanceId, model), token).ConfigureAwait(false);
            return selected is >= 200 and < 300 ? "the team is using Gemini" : "Gemini could not be selected";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "setting up Gemini timed out";
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return "Gemini could not be reached";
        }
    }

    private static async Task<string> PrepareOllamaAsync(HttpClient client, Uri baseUri, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var token = timeout.Token;
        try
        {
            var engines = EnginesFrom(await GetAsync(client, baseUri, "api/health/engines", token).ConfigureAwait(false));
            if (engines is null) return "could not read how many engines are available";
            if (engines > 0) return "an engine is already available";

            var listed = await AgentRuntimeConversation.ListBotsAsync(client, baseUri, token).ConfigureAwait(false);
            if (listed.Failure is not null) return "could not list the team";
            var bot = AgentRuntimeConversation.ChooseBot(listed.Bots);
            if (bot?.HasModel == true) return "the team already has a model selected";

            var models = ModelsFromOllamaStatus(await GetAsync(client, baseUri, "api/instances/ollama", token).ConfigureAwait(false));
            var model = Choose(models);
            if (model is null) return "Ollama is not ready with a chat model";

            var added = await PostJsonAsync(client, baseUri, "api/instances/openai-compat", AddBody(model.Value.Name), token).ConfigureAwait(false);
            var instanceId = InstanceIdFromAdd(added.Status, added.Body);
            if (instanceId is null) return "Ollama was not added";
            if (bot is null) return $"local model {model.Value.Name} is available";

            var selected = await PatchJsonAsync(client, baseUri, "api/bots/" + Uri.EscapeDataString(bot.Value.Id), SelectBody(instanceId, model.Value.Name), token).ConfigureAwait(false);
            return selected is >= 200 and < 300
                ? $"the team is using the local model {model.Value.Name}"
                : "the local model could not be selected";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "looking for a local model timed out";
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return "the local model could not be reached";
        }
    }

    private static string GeminiBody(string geminiKey, string modelName) =>
        JsonSerializer.Serialize(new
        {
            displayName = "Gemini",
            url = GeminiOpenAiUrl,
            key = geminiKey,
            models = new[] { modelName },
        });

    private static string AddBody(string modelName) =>
        JsonSerializer.Serialize(new
        {
            displayName = "Ollama",
            url = OllamaOpenAiUrl,
            key = PlaceholderKey,
            catalog = "ollama",
            local = true,
            models = new[] { modelName },
        });

    private static string SelectBody(string instanceId, string modelName) =>
        JsonSerializer.Serialize(new { modelSelection = new { instanceId, model = modelName } });

    private static async Task<string> GetAsync(HttpClient client, Uri baseUri, string path, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(Route(baseUri, path), cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<(int Status, string Body)> PostJsonAsync(HttpClient client, Uri baseUri, string path, string json, CancellationToken cancellationToken)
    {
        using var content = new StringContent(json, Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await client.PostAsync(Route(baseUri, path), content, cancellationToken).ConfigureAwait(false);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
    }

    private static async Task<int> PatchJsonAsync(HttpClient client, Uri baseUri, string path, string json, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, Route(baseUri, path));
        request.Content = new StringContent(json, Encoding.UTF8);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return (int)response.StatusCode;
    }

    private static Uri Route(Uri baseUri, string path)
    {
        var rooted = baseUri.AbsoluteUri.EndsWith('/') ? baseUri : new Uri(baseUri.AbsoluteUri + "/");
        return new Uri(rooted, path);
    }

    private static bool IsModelName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 200 && name.All(character => !char.IsControl(character));

    private static bool IsInstanceId(string? id) =>
        id is not null && id.StartsWith("openai-compat-", StringComparison.Ordinal) && id.Length <= 80
        && id.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');

    private static bool Flag(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? TextIn(string json, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Text(document.RootElement, name);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
