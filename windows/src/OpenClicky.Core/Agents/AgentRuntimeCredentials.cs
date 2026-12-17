// The runtime reads its OpenAI key from OMB_OPENAI_API_KEY (server/config.ts). The desktop already
// keeps that key in shell.json. It is handed to the runtime process only, and an operator-set
// value on that process is left alone. The key is never returned or written into this repository.

namespace HiKlickey.Core.Agents;

public static class AgentRuntimeCredentials
{
    public const string OpenAIEnvironmentVariable = "OMB_OPENAI_API_KEY";

    /// <summary>
    /// The source server admits browsers on this machine when this is exactly "1"
    /// (server/request-auth.ts localBrowserTrust). A packaged server ignores it.
    /// An operator-set value is left alone.
    /// </summary>
    public const string LocalBrowserTrustVariable = "OMB_DEV_TRUST_LOCAL_BROWSER";

    /// <summary>Whether the runtime process will see an OpenAI key. The key itself stays in <paramref name="environment"/>.</summary>
    public static bool HandOpenAIKey(IDictionary<string, string?> environment, string? openAIKey)
    {
        if (environment.TryGetValue(OpenAIEnvironmentVariable, out var existing) && !string.IsNullOrWhiteSpace(existing))
            return true;
        if (string.IsNullOrWhiteSpace(openAIKey)) return false;
        environment[OpenAIEnvironmentVariable] = openAIKey.Trim();
        return true;
    }

    /// <summary>Lets the Island's own page in on a development server this app starts. Does not remove pairing for other clients.</summary>
    public static void HandLocalBrowserTrust(IDictionary<string, string?> environment)
    {
        if (environment.TryGetValue(LocalBrowserTrustVariable, out var existing) && !string.IsNullOrWhiteSpace(existing))
            return;
        environment[LocalBrowserTrustVariable] = "1";
    }
}
