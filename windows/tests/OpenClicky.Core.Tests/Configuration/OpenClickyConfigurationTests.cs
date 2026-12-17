// Ports HiKlickeyConfigurationTests.swift: the user's provider keys from shell.json reach the CLI
// under HiKlickey names, never as OPENAI_API_KEY; shell.json updates keep what they don't touch.

using System.Text.Json.Nodes;
using HiKlickey.Core.Configuration;

namespace HiKlickey.Core.Tests.Configuration;

public sealed class HiKlickeyConfigurationTests : IDisposable
{
    private readonly string temporaryDirectory = Path.Combine(Path.GetTempPath(), $"HiKlickey-settings-test-{Guid.NewGuid()}");

    public HiKlickeyConfigurationTests() => Directory.CreateDirectory(temporaryDirectory);

    public void Dispose()
    {
        try { Directory.Delete(temporaryDirectory, recursive: true); } catch (IOException) { }
    }

    private static readonly IReadOnlyDictionary<string, string> NoEnvironment = new Dictionary<string, string>();

    private string TemporarySettingsFile(string contents)
    {
        var filePath = Path.Combine(temporaryDirectory, "shell.json");
        File.WriteAllText(filePath, contents);
        return filePath;
    }

    private static JsonObject JsonObjectAt(string filePath) => JsonNode.Parse(File.ReadAllText(filePath))!.AsObject();

    [Fact]
    public void AnOwnKeyIsEnoughForModelCallsWithNoAccount()
    {
        var settings = new HiKlickeyShellSettings { OpenaiApiKey = " sk-user ", AnthropicApiKey = "" };
        Assert.True(HiKlickeyConfiguration.UsesOwnKeysFor(settings));
        Assert.True(HiKlickeyConfiguration.IsConfiguredFor(settings));
        Assert.True(HiKlickeyConfiguration.IsConfiguredFor(new HiKlickeyShellSettings { AnthropicApiKey = "ak-user" }));
        Assert.True(HiKlickeyConfiguration.IsConfiguredFor(new HiKlickeyShellSettings { Token = "tok" }));
        Assert.False(HiKlickeyConfiguration.UsesOwnKeysFor(new HiKlickeyShellSettings()));
        Assert.False(HiKlickeyConfiguration.IsConfiguredFor(new HiKlickeyShellSettings()));
    }

    [Fact]
    public void CliEnvironmentCarriesTheUserKeysUnderHiKlickeyNames()
    {
        var settings = new HiKlickeyShellSettings { OpenaiApiKey = "sk-user", Token = "tok" };
        var baseEnvironment = new Dictionary<string, string> { ["OPENAI_API_KEY"] = "sk-leaked", ["ANTHROPIC_API_KEY"] = "ak-leaked", ["PATH"] = "C:\\bin" };
        var environment = HiKlickeyConfiguration.CliProcessEnvironmentFor(settings, baseEnvironment);
        Assert.Equal("sk-user", environment["HiKlickey_OPENAI_KEY"]);
        Assert.Equal("tok", environment["HiKlickey_TOKEN"]);
        Assert.False(environment.ContainsKey("OPENAI_API_KEY"));
        Assert.False(environment.ContainsKey("ANTHROPIC_API_KEY"));
        Assert.False(environment.ContainsKey("HiKlickey_ANTHROPIC_KEY"));
        Assert.Equal(HiKlickeyConfiguration.HostedBackendUrl, environment["BACKEND_URL"]);
        Assert.EndsWith("C:\\bin", environment["PATH"]);
    }

    [Fact]
    public void TheCliEnvironmentStripsKeysWhateverTheirCase()
    {
        if (!OperatingSystem.IsWindows()) return;
        var environment = HiKlickeyConfiguration.CliProcessEnvironmentFor(new HiKlickeyShellSettings(),
            new Dictionary<string, string> { ["openai_api_key"] = "sk-leaked" });
        Assert.DoesNotContain(environment.Keys, key => key.Equals("OPENAI_API_KEY", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheBackendUrlLosesItsTrailingSlashes()
    {
        var environment = HiKlickeyConfiguration.CliProcessEnvironmentFor(new HiKlickeyShellSettings { BackendUrl = " http://localhost:8787// " }, NoEnvironment);
        Assert.Equal("http://localhost:8787", environment["BACKEND_URL"]);
    }

    [Fact]
    public void ResolvedCuaDriverBinAnExplicitSettingWins()
    {
        var settings = new HiKlickeyShellSettings { CuaDriverBin = " C:\\custom\\cua-driver.exe " };
        var resolved = HiKlickeyConfiguration.ResolveCuaDriverBin(settings,
            new Dictionary<string, string> { ["CUA_DRIVER_BIN"] = "C:\\should\\be\\ignored" }, _ => true);
        Assert.Equal("C:\\custom\\cua-driver.exe", resolved);
    }

    [Fact]
    public void ResolvedCuaDriverBinAnExplicitEmptyStringDisablesIt()
    {
        var settings = new HiKlickeyShellSettings { CuaDriverBin = "" };
        Assert.Null(HiKlickeyConfiguration.ResolveCuaDriverBin(settings,
            new Dictionary<string, string> { ["CUA_DRIVER_BIN"] = "C:\\should\\also\\be\\ignored" }, _ => true));
    }

    [Fact]
    public void ResolvedCuaDriverBinFallsBackToTheEnvironmentThenAutoDiscovery()
    {
        var settings = new HiKlickeyShellSettings();
        Assert.Equal("C:\\env\\cua-driver.exe", HiKlickeyConfiguration.ResolveCuaDriverBin(settings,
            new Dictionary<string, string> { ["CUA_DRIVER_BIN"] = "C:\\env\\cua-driver.exe" }, _ => true));
        // Neither set: the first candidate the injected check reports executable wins, never the real disk.
        var second = HiKlickeyConfiguration.CuaDriverCandidates[1];
        Assert.Equal(second, HiKlickeyConfiguration.ResolveCuaDriverBin(settings, NoEnvironment, path => path == second));
        Assert.Null(HiKlickeyConfiguration.ResolveCuaDriverBin(settings, NoEnvironment, _ => false));
    }

    [Fact]
    public void WritableRootsReachTheCliOnlyWhenTheUserSetsThem()
    {
        Assert.False(HiKlickeyConfiguration.CliProcessEnvironmentFor(new HiKlickeyShellSettings(), NoEnvironment).ContainsKey("HiKlickey_WRITABLE_ROOTS"));
        var settings = new HiKlickeyShellSettings { WritableRoots = ["~/Desktop", "D:\\Work"] };
        Assert.Equal("~/Desktop,D:\\Work", HiKlickeyConfiguration.CliProcessEnvironmentFor(settings, NoEnvironment)["HiKlickey_WRITABLE_ROOTS"]);
    }

    // MARK: - shell.json writes

    [Fact]
    public void WritingSettingsCreatesTheDirectoryAndTheFile()
    {
        var filePath = Path.Combine(temporaryDirectory, "nested", "shell.json");
        HiKlickeyConfiguration.WriteShellSettingsData("{}", filePath);
        Assert.Equal("{}", File.ReadAllText(filePath));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(filePath));
        }
        // No temp file is left beside it.
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(filePath)!));
    }

    [Fact]
    public void WritingSettingsReplacesAnExistingFile()
    {
        var filePath = TemporarySettingsFile("{}");
        HiKlickeyConfiguration.WriteShellSettingsData("{\"token\":\"tok\"}", filePath);
        Assert.Equal("{\"token\":\"tok\"}", File.ReadAllText(filePath));
    }

    // MARK: - shell.json updates (F-27)

    [Fact]
    public void AnUpdateNeverRewritesAFileThatDoesNotDecode()
    {
        const string original = """{"token":"old","sarvamKey":"sk-sarvam","openaiApiKey":"sk-openai","voiceSeconds":"5"}""";
        var filePath = TemporarySettingsFile(original);

        var written = HiKlickeyConfiguration.Update(filePath, settings => settings.Token = "new");

        Assert.False(written);
        Assert.Equal(original, File.ReadAllText(filePath));
        var reading = Assert.IsType<HiKlickeyConfiguration.SettingsFileReading.Unreadable>(HiKlickeyConfiguration.ReadSettingsFile(filePath));
        Assert.Equal("\"voiceSeconds\" has the wrong kind of value", reading.Reason);
    }

    [Fact]
    public void AnUpdateNeverRewritesAFileThatIsNotJson()
    {
        const string original = "{ token: oops";
        var filePath = TemporarySettingsFile(original);
        Assert.False(HiKlickeyConfiguration.Update(filePath, settings => settings.Token = "new"));
        Assert.Equal(original, File.ReadAllText(filePath));
        var reading = Assert.IsType<HiKlickeyConfiguration.SettingsFileReading.Unreadable>(HiKlickeyConfiguration.ReadSettingsFile(filePath));
        Assert.Equal("it isn't valid json", reading.Reason);
    }

    [Fact]
    public void AnUpdateKeepsFieldsItDoesNotKnow()
    {
        var filePath = TemporarySettingsFile("""{"token":"old","sarvamKey":"sk-sarvam","futureSetting":{"depth":2},"refreshToken":"r1"}""");

        var written = HiKlickeyConfiguration.Update(filePath, settings =>
        {
            settings.Token = "new";
            settings.RefreshToken = null;
        });

        Assert.True(written);
        var jsonObject = JsonObjectAt(filePath);
        Assert.Equal("new", (string?)jsonObject["token"]);
        Assert.Equal("sk-sarvam", (string?)jsonObject["sarvamKey"]);
        Assert.Equal(2, (int?)jsonObject["futureSetting"]?["depth"]);
        Assert.False(jsonObject.ContainsKey("refreshToken"));
        // Defaults the file never spelled out are not written into it.
        Assert.False(jsonObject.ContainsKey("voiceSeconds"));
    }

    [Fact]
    public void AFileWithOnlySomeFieldsReads()
    {
        var filePath = TemporarySettingsFile("""{"token":"tok","sarvamKey":"sk-sarvam"}""");
        var settings = HiKlickeyConfiguration.Load(filePath, NoEnvironment);
        Assert.Equal("tok", settings.Token);
        Assert.Equal("sk-sarvam", settings.SarvamKey);
        Assert.Equal(5, settings.VoiceSeconds);
        Assert.Equal(HiKlickeyConfiguration.HostedBackendUrl, settings.BackendUrl);
        Assert.Equal(["HiKlickey"], settings.CliCommand);
    }

    [Fact]
    public void AnEmptyFileReadsAsTheDefaults()
    {
        var filePath = TemporarySettingsFile("  \n");
        Assert.IsType<HiKlickeyConfiguration.SettingsFileReading.Readable>(HiKlickeyConfiguration.ReadSettingsFile(filePath));
    }

    [Fact]
    public void EnvironmentOverridesAreNeverWrittenToTheFile()
    {
        var filePath = TemporarySettingsFile("""{"token":"old","backendUrl":"https://api.example.com"}""");
        var environment = new Dictionary<string, string> { ["BACKEND_URL"] = "http://localhost:8787", ["HiKlickey_MODEL"] = "local-model" };

        Assert.Equal("http://localhost:8787", HiKlickeyConfiguration.Load(filePath, environment).BackendUrl);
        Assert.True(HiKlickeyConfiguration.Update(filePath, settings => settings.Token = "new"));

        var jsonObject = JsonObjectAt(filePath);
        Assert.Equal("https://api.example.com", (string?)jsonObject["backendUrl"]);
        Assert.False(jsonObject.ContainsKey("model"));
        Assert.Equal("new", (string?)jsonObject["token"]);
    }

    [Fact]
    public void TheCliOverrideIsSplitOnSpaces()
    {
        var settings = HiKlickeyConfiguration.Load(Path.Combine(temporaryDirectory, "missing.json"),
            new Dictionary<string, string> { ["HiKlickey_SHELL_CLI"] = "node C:\\oc\\agent\\dist\\cli.js" });
        Assert.Equal(["node", "C:\\oc\\agent\\dist\\cli.js"], settings.CliCommand);
    }

    [Fact]
    public void AnUpdateCreatesAMissingFile()
    {
        var filePath = Path.Combine(temporaryDirectory, "new", "shell.json");
        Assert.True(HiKlickeyConfiguration.Update(filePath, settings => settings.Token = "tok"));
        Assert.Equal("tok", HiKlickeyConfiguration.Load(filePath, NoEnvironment).Token);
    }

    [Fact]
    public void TheFileUsesTheMacsKeyNames()
    {
        var settings = new HiKlickeyShellSettings { OpenaiApiKey = "o", XaiApiKey = "x", OpenCodeApiKey = "z", UseClaudeCodePlan = true, TokenExpiresAt = 12.5 };
        var jsonObject = JsonNode.Parse(settings.Encode())!.AsObject();
        Assert.Equal("o", (string?)jsonObject["openaiApiKey"]);
        Assert.Equal("x", (string?)jsonObject["xaiApiKey"]);
        Assert.Equal("z", (string?)jsonObject["openCodeApiKey"]);
        Assert.True((bool?)jsonObject["useClaudeCodePlan"]);
        Assert.Equal(12.5, (double?)jsonObject["tokenExpiresAt"]);
        Assert.False(jsonObject.ContainsKey("anthropicApiKey")); // null is left out, as Swift's encoder does
    }

    [Fact]
    public void AppSkillsComeFromTheCheckoutTheCliRunsFrom()
    {
        var root = Path.Combine(temporaryDirectory, "repo");
        Directory.CreateDirectory(Path.Combine(root, "app-skills"));
        Directory.CreateDirectory(Path.Combine(root, "agent", "dist"));
        var settings = new HiKlickeyShellSettings { CliCommand = ["node", Path.Combine(root, "agent", "dist", "cli.js")] };
        Assert.Equal(Path.Combine(root, "app-skills"), HiKlickeyConfiguration.AppSkillsDirectoryFor(settings));
        settings.AppSkillsPath = Path.Combine(temporaryDirectory, "mine");
        Assert.Equal(Path.Combine(temporaryDirectory, "mine"), HiKlickeyConfiguration.AppSkillsDirectoryFor(settings));
    }

    [Fact]
    public void AuthorizeAddsTheBearerOnlyWithAToken()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "https://backend.test/billing/me");
        HiKlickeyConfiguration.Authorize(request, null);
        Assert.False(request.Headers.Contains("Authorization"));
        HiKlickeyConfiguration.Authorize(request, "tok");
        Assert.Equal("Bearer tok", request.Headers.GetValues("Authorization").Single());
    }

    [Fact]
    public void TheCredentialFingerprintNamesWhatALiveSessionDependsOn()
    {
        var before = new HiKlickeyShellSettings { Token = "a" };
        var after = before.Clone();
        after.Model = "other";
        Assert.Equal(HiKlickeyConfiguration.CredentialFingerprint(before), HiKlickeyConfiguration.CredentialFingerprint(after));
        after.AnthropicApiKey = "ak";
        Assert.NotEqual(HiKlickeyConfiguration.CredentialFingerprint(before), HiKlickeyConfiguration.CredentialFingerprint(after));
        // A Gemini key or a fast voice pick can move realtime to another vendor.
        var geminiAdded = before.Clone();
        geminiAdded.GeminiApiKey = "g";
        Assert.NotEqual(HiKlickeyConfiguration.CredentialFingerprint(before), HiKlickeyConfiguration.CredentialFingerprint(geminiAdded));
        var providerPicked = before.Clone();
        providerPicked.RealtimeProvider = "gemini";
        Assert.NotEqual(HiKlickeyConfiguration.CredentialFingerprint(before), HiKlickeyConfiguration.CredentialFingerprint(providerPicked));
    }
}
