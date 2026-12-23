// The window on its own, against real Core objects in a throwaway data root (HiKlickeyPaths
// .OverrideRoots) with some seeded takes, words and snippets: for looking at the pages without the
// rest of the app. Integration: Program.cs calls MainWindowDemo.Run(args) for
// `--HiKlickey-window-demo`; `--shots <folder>` also saves a screenshot of every page, light and
// dark, then closes (windows/docs/screenshots/window-*.png were made this way); `--language ur` shows it in Urdu.

using System.IO;
using System.Net.Http;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using HiKlickey.Core.Agents;
using HiKlickey.Core.Companion;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Dictation;
using HiKlickey.Core.Pointing;
using HiKlickey.Core.Settings;
using HiKlickey.Windows.Agents;
using HiKlickey.Windows.Island;
using HiKlickey.Windows.Platform;

namespace HiKlickey.Windows.AppWindow;

public static class MainWindowDemo
{
    /// <summary>Opens the window over a seeded temporary data root. Blocks until it closes when it starts its own Application.</summary>
    public static void Run(string[]? args = null)
    {
        args ??= [];
        var shotsIndex = Array.IndexOf(args, "--shots");
        var shotsFolder = shotsIndex >= 0 && shotsIndex + 1 < args.Length ? Path.GetFullPath(args[shotsIndex + 1]) : null;
        var pageIndex = Array.IndexOf(args, "--page");
        var onlyPage = pageIndex >= 0 && pageIndex + 1 < args.Length ? args[pageIndex + 1] : null;
        // --language ur shows the window in Urdu, whatever Settings say.
        var languageIndex = Array.IndexOf(args, "--language");
        if (languageIndex >= 0 && languageIndex + 1 < args.Length) HiKlickey.Core.Localization.L.SetLanguage(args[languageIndex + 1]);

        var root = Path.Combine(Path.GetTempPath(), "HiKlickey-window-demo-" + Guid.NewGuid().ToString("N")[..8]);
        HiKlickeyPaths.OverrideRoots(Path.Combine(root, "home"), Path.Combine(root, "local"));
        Directory.CreateDirectory(HiKlickeyPaths.SettingsDirectory);
        Directory.CreateDirectory(HiKlickeyPaths.AppDataDirectory);
        AppLog.UseFile(Path.Combine(root, "app.log"));

        var ownsApplication = Application.Current is null;
        var application = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };

        var preferences = new Preferences(HiKlickeyPaths.PreferencesFile);
        // The tour starts on its own the first time General opens; the demo starts it only when asked.
        preferences.Set(SettingsTourController.HasPlayedKey, !args.Contains("--tour"));
        var settings = new DictationSettings(preferences);
        // --speech-server <address>: Your models shows a speech server turned on, hearing and speaking.
        var speechServerIndex = Array.IndexOf(args, "--speech-server");
        var speechServer = speechServerIndex >= 0 && speechServerIndex + 1 < args.Length ? args[speechServerIndex + 1] : null;
        HiKlickeyConfiguration.Update(shell =>
        {
            shell.OpenaiApiKey = "sk-demo-not-a-real-key-7f3a";
            shell.ElevenLabsApiKey = "sk_demo_voice_19c2";
            if (speechServer is null) return;
            shell.SpeechServerUrl = speechServer;
            shell.SpeechServerHearingModel = "gemma4:e2b-it-qat";
            shell.SpeechServerVoiceModel = "speaches-ai/Kokoro-82M-v1.0-ONNX";
            shell.SpeechServerVoice = "af_heart";
            shell.SpeechVoice = "server";
        });
        var spaceStore = new DictationSpaceStore(HiKlickeyPaths.DictationDirectory);
        SeedSpace(spaceStore);
        TakeStore? takeStore = null;
        try
        {
            takeStore = new TakeStore(HiKlickeyPaths.DictationDatabaseFile);
            SeedTakes(takeStore);
        }
        catch (TakeStoreException error)
        {
            AppLog.Write($"window demo: no history: {error.Message}");
        }
        var platform = new PlatformServices(application.Dispatcher);
        var services = MainWindowServices.Detached(platform, settings, spaceStore, takeStore, new TakeAudioStore(), preferences);
        void Cleanup()
        {
            takeStore?.Dispose();
            HiKlickeyPaths.ResetOverrides();
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (args.Contains("--island-smoke"))
        {
            var fixtureIndex = Array.IndexOf(args, "--workspace-fixture");
            var fixture = fixtureIndex >= 0 ? new Uri(args[fixtureIndex + 1], UriKind.Absolute) : null;
            if (fixture is not null && (!AgentRuntimeEndpoints.IsWorkspaceOrigin(fixture, fixture.AbsoluteUri) ||
                fixture.Port == AgentRuntimeEndpoints.DefaultPort || fixture.PathAndQuery != "/"))
                throw new ArgumentException("Use a dedicated loopback verification server, never the live profile.");
            try { RunIslandSmoke(application, platform, services, settings, shotsFolder, fixture); }
            finally { Cleanup(); }
            return;
        }
        var window = new DictationWindow(services) { HidesOnClose = false };
        window.Closed += (_, _) => Cleanup();
        if (shotsFolder is not null)
        {
            window.Loaded += async (_, _) => await TakeScreenshotsAsync(window, settings, shotsFolder, onlyPage);
        }
        window.Open(section: DictationSection.Words);
        if (ownsApplication) application.Run(window);
    }

    // Exercise the layered HWND, not the standalone Fluent demo window. Only the demo profile is used.
    private static void RunIslandSmoke(Application app, PlatformServices platform, MainWindowServices services,
        DictationSettings settings, string? shotsFolder, Uri? fixture)
    {
        var hub = new IslandCompanionModel();
        using var manager = new IslandWindowManager(hub, null, platform.Screens);
        SettingsSurface? surface = null;
        hub.SettingsRequested += _ => surface = manager.ShowSettings(services, null, null);
        app.Startup += async (_, _) =>
        {
            settings.Appearance = DictationAppearance.Dark;
            manager.Show();
            manager.OpenPanel();
            var island = manager.Windows.Single(w => w.Model.IsPinnedOpen);
            var handle = new WindowInteropHelper(island).Handle;
            hub.OpenSettingsCommand.Execute(IslandSettingsDestination.Resume);
            await Delay(850);
            var pages = surface ?? throw new InvalidOperationException("Settings did not open.");
            void CheckHost()
            {
                if (pages.OwnerWindow != island || new WindowInteropHelper(island).Handle != handle ||
                    app.Windows.OfType<Window>().Any(w => w.IsVisible && w is not IslandWindow) ||
                    FindScroller(island) is not { IsVisible: true, ActualHeight: > 0 })
                    throw new InvalidOperationException("Settings did not render inside the original Island.");
            }
            CheckHost();
            if (shotsFolder is not null) CaptureIsland(island, shotsFolder, "island-settings");
            var destinations = DictationSettingsPages.AllCases.Select(DictationDestination.Of)
                .Concat(DictationSettingsPages.SidebarPages.SelectMany(page => SettingsLayout.SectionsOf(page)
                    .Select(group => DictationDestination.Of(page, group.Title!))))
                .Concat(DictationSections.AllCases.Select(DictationDestination.Of));
            foreach (var destination in destinations)
            {
                pages.Model.Select(destination);
                await Delay(100);
                CheckHost();
                if (pages.Model.Destination != destination.Landing()) throw new InvalidOperationException($"Lost route {destination}.");
            }
            pages.Model.SearchText = "motion";
            var previous = pages.Model.Destination;
            var editor = new SettingsSheet(island, settings, "Draft", 420);
            var input = new TextBox { Text = "unsaved" };
            editor.SetBody(input);
            var editing = editor.ShowAsync();
            var confirmation = SettingsSheet.ConfirmAsync(island, settings, "Confirm", "Test only", "Confirm");
            await Delay(150);
            CheckHost();
            if (pages.TopSheet == editor || confirmation.IsCompleted || !IslandSettingsHost.GoBack(pages))
                throw new InvalidOperationException("Nested confirmation did not open.");
            if (await confirmation || pages.TopSheet != editor || !editor.IsEnabled)
                throw new InvalidOperationException("Cancel did not return to the editor.");
            island.Model.Dismiss();
            await Delay(500);
            if (island.Model.Expansion != IslandExpansion.Collapsed || pages.IsVisible)
                throw new InvalidOperationException("Settings did not collapse.");
            hub.OpenSettingsCommand.Execute(IslandSettingsDestination.Resume);
            await Delay(600);
            CheckHost();
            if (surface != pages || pages.Model.Destination != previous || pages.Model.SearchText != "motion" ||
                pages.TopSheet != editor || !input.IsVisible || input.Text != "unsaved" || editing.IsCompleted)
                throw new InvalidOperationException("Reopening lost settings state.");
            editor.Close();
            await editing;
            if (!IslandSettingsHost.GoBack(pages) || pages.Model.IsSearching)
                throw new InvalidOperationException("Back did not clear the settings search.");
            manager.HideSettings();
            if (fixture is not null) await CheckWorkspaceAsync(island, hub, fixture, shotsFolder);
            app.Shutdown();
        };
        app.Run();
    }

    private static void CaptureIsland(IslandWindow island, string folder, string name)
    {
        Directory.CreateDirectory(folder);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(island.ActualWidth), (int)Math.Ceiling(island.ActualHeight),
            96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(island);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(folder, name + ".png"));
        png.Save(output);
    }

    private static async Task CheckWorkspaceAsync(IslandWindow island, IslandCompanionModel hub, Uri endpoint, string? shots)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var handle = new WindowInteropHelper(island).Handle;
        var workspace = new AgentWorkspaceView(endpoint, token => AgentRuntimeProbe.CheckAsync(client, endpoint, token));
        island.AttachWorkspace(workspace);
        island.Model.SelectComponent(IslandComponentRegistry.WorkspaceId);
        var deadline = DateTime.UtcNow.AddSeconds(40);
        const string ready = "document.documentElement.dataset.hiklickyIsland === 'true' && !!document.querySelector('[data-look=app] [data-tour=composer] textarea')";
        while (workspace.Page is not { } current || await current.ExecuteScriptAsync(ready) != "true")
        {
            if (DateTime.UtcNow >= deadline) throw new InvalidOperationException("The fixture workspace did not mount.");
            await Delay(150);
        }
        var page = workspace.Page!;
        await page.ExecuteScriptAsync("void (window.__islandSmokeDocument = document)");
        await Delay(850);
        if (shots is not null) CaptureIsland(island, shots, "island-workspace");
        // Exercise the actual React draft handler in the temporary fixture, without sending a turn.
        await page.ExecuteScriptAsync("""
            (() => {
              const field = document.querySelector('[data-tour=composer] textarea');
              Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value').set.call(field, 'Review the meeting notes');
              field.dispatchEvent(new Event('input', { bubbles: true }));
            })()
            """);
        await Delay(200);
        hub.OpenSettingsCommand.Execute(IslandSettingsDestination.Resume);
        await Delay(500);
        if (workspace.IsVisible || island.ActiveSettings is null) throw new InvalidOperationException("Settings did not replace Team.");
        island.Model.LeaveSettings();
        await Delay(450);
        if (!workspace.IsVisible) throw new InvalidOperationException("Back from Settings did not restore Team.");
        island.Model.Dismiss();
        await Delay(550);
        if (workspace.IsVisible) throw new InvalidOperationException("The collapsed Island still displays Team.");
        var geometry = island.Model.Geometry;
        island.Model.Geometry = geometry with { VisibleFrame = new ScreenRect(geometry.ScreenFrame.MidX - 392,
            geometry.VisibleFrame.Top, 784, 536) };
        Overlay.IslandMotion.Reduced = true;
        workspace.SyncMotion();
        island.Model.SelectComponent(IslandComponentRegistry.WorkspaceId);
        await Delay(900);
        if (new WindowInteropHelper(island).Handle != handle || Window.GetWindow(workspace) != island ||
            !workspace.IsVisible || workspace.ActualHeight <= 0 || workspace.Page != page ||
            Application.Current.Windows.OfType<Window>().Any(w => w.IsVisible && w is not IslandWindow) ||
            await page.ExecuteScriptAsync("window.__islandSmokeDocument === document") != "true")
            throw new InvalidOperationException("The workspace lost its window, page or document when reopened.");
        if (await page.ExecuteScriptAsync("innerWidth < 768 && document.documentElement.dataset.hiklickyReduceMotion === 'true'") != "true")
            throw new InvalidOperationException("Narrow layout or native reduced motion did not reach the workspace.");
        if (await page.ExecuteScriptAsync("document.querySelector('[data-tour=composer] textarea')?.value === 'Review the meeting notes'") != "true")
            throw new InvalidOperationException("The workspace lost the unsent chat draft.");
        if (shots is not null) CaptureIsland(island, shots, "island-workspace-narrow");
        await page.ExecuteScriptAsync("window.chrome.webview.postMessage('hiklicky.island.back.v1')");
        await Delay(350);
        if (workspace.IsVisible) throw new InvalidOperationException("Workspace Back did not return to the Island.");
    }

    private static void SeedSpace(DictationSpaceStore spaceStore)
    {
        spaceStore.Update(space =>
        {
            space.Dictionary.Add(new DictionaryTerm("Siobhán", ["shivon", "shiv on"]));
            space.Dictionary.Add(new DictionaryTerm("HiKlickey", ["open clicky"]));
            space.Dictionary.Add(new DictionaryTerm("Kubernetes", ["cooper netties"]));
            space.Shortcuts.Add(new SpokenShortcut("my sign-off", "Thanks,\nPrasanth"));
            space.Shortcuts.Add(new SpokenShortcut("my address", "12 Example Street, Auckland 1010"));
        });
    }

    private static void SeedTakes(TakeStore takeStore)
    {
        var now = DateTimeOffset.Now;
        TakeRecord Take(double hoursAgo, string text, string processName, string appName, TakeMode mode = TakeMode.Dictate,
            TakeStatus status = TakeStatus.Complete, string? failure = null, bool pinned = false) => new()
        {
            CreatedAt = now.AddHours(-hoursAgo),
            Mode = mode,
            Status = status,
            RawText = text.ToLower(CultureInfo.InvariantCulture).TrimEnd('.'),
            FormattedText = text,
            AppProcessName = processName,
            AppName = appName,
            Engine = "offline",
            DurationSeconds = 4 + text.Length / 20.0,
            PasteOutcome = status == TakeStatus.Complete ? TakePasteOutcome.Verified : TakePasteOutcome.None,
            Pinned = pinned,
            FailureReason = failure,
        };
        var takes = new[]
        {
            Take(0.2, "Can we move the design review to Thursday afternoon? Friday is packed.", "slack.exe", "Slack"),
            Take(0.6, "Thanks for the notes, I'll fold them into the next draft and send it round tomorrow.", "OUTLOOK.EXE", "Outlook", pinned: true),
            Take(1.1, "", "chrome.exe", "Google Chrome", status: TakeStatus.Failed, failure: "no internet"),
            Take(1.5, "Make this more formal", "OUTLOOK.EXE", "Outlook", mode: TakeMode.Edit),
            Take(2.4, "rename the helper to settings tour targets and run the tests again", "Code.exe", "Visual Studio Code"),
            Take(26, "Remind me to call Siobhán about the Kubernetes migration.", "notepad.exe", "Notepad"),
            Take(28, "The orb should hide when idle, but the box stays open after a failed paste.", "Code.exe", "Visual Studio Code"),
            Take(50, "Dinner at seven? I'll bring dessert.", "WhatsApp.exe", "WhatsApp"),
            Take(75, "HiKlickey now runs on Windows too.", "chrome.exe", "Google Chrome"),
            Take(100, "Send the invoice for October before Friday.", "OUTLOOK.EXE", "Outlook"),
        };
        foreach (var take in takes) takeStore.Insert(take);
        takeStore.Revise(takes[0].Id, "Can we move the design review to Thursday afternoon? Friday is full.", "history");
    }

    // MARK: - screenshots

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out NativeRect value, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    private const int ExtendedFrameBounds = 9;

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr window, IntPtr deviceContext, uint flags);

    private const uint RenderFullContent = 2;

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    /// <summary>Every page in sidebar order, then the pages opened from rows, light then dark, plus the search results and the page ends.</summary>
    private static async Task TakeScreenshotsAsync(DictationWindow window, DictationSettings settings, string folder, string? onlyPage)
    {
        Directory.CreateDirectory(folder);
        window.Topmost = true;
        // Out of the window, so no row shows a hover.
        SetCursorPos(0, 0);
        await Delay(1200);
        foreach (var appearance in new[] { DictationAppearance.Light, DictationAppearance.Dark })
        {
            settings.Appearance = appearance;
            var themeName = appearance == DictationAppearance.Light ? "light" : "dark";
            await Delay(500);
            DictationDestination[] destinations =
            [
                .. DictationDestination.SidebarOrder,
                .. DictationSettingsPages.AllCases.Where(page => page.SidebarPage() != page).Select(DictationDestination.Of),
                .. DictationSettingsPages.SidebarPages.SelectMany(page => SettingsLayout.SectionsOf(page).Select(section => DictationDestination.Of(page, section.Title!))),
                .. DictationSections.AllCases.Select(DictationDestination.Of),
            ];
            foreach (var destination in destinations)
            {
                var name = destination.Page is { } page
                    ? destination.PageSection is { } pageSection ? $"{page.RawValue()}-{SettingsTourTargets.SectionSlug(pageSection)}" : page.RawValue()
                    : destination.Section!.Value.RawValue();
                if (onlyPage is not null && onlyPage != name) continue;
                window.Model.Select(destination);
                await Delay(700);
                FindScroller(window)?.ScrollToTop();
                await Delay(250);
                Capture(window, Path.Combine(folder, $"window-{name}-{themeName}.png"));
                if (FindScroller(window) is { } scroller && scroller.ScrollableHeight > 40)
                {
                    scroller.ScrollToEnd();
                    await Delay(400);
                    Capture(window, Path.Combine(folder, $"window-{name}-{themeName}-end.png"));
                }
            }
            if (onlyPage is null || onlyPage == "search")
            {
                window.Model.SearchText = "key";
                await Delay(700);
                Capture(window, Path.Combine(folder, $"window-search-{themeName}.png"));
                window.Model.SearchText = "";
            }
        }
        window.Close();
    }

    private static ScrollViewer? FindScroller(DependencyObject root)
    {
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, index);
            if (child is SettingsFormView or WordsPageView or WritingPageView) return (ScrollViewer)child;
            if (FindScroller(child) is { } found) return found;
        }
        return null;
    }

    private static Task Delay(int milliseconds)
    {
        var completion = new TaskCompletionSource();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            completion.SetResult();
        };
        timer.Start();
        return completion.Task;
    }

    private static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var handle = new WindowInteropHelper(window).Handle;
        if (DwmGetWindowAttribute(handle, ExtendedFrameBounds, out var bounds, Marshal.SizeOf<NativeRect>()) != 0) return;
        // The window draws itself (PrintWindow), so an always-on-top window in front of it never ends up in the picture
        // (a running HiKlickey's own did, leaving the shots blank); cut to its visible frame.
        if (!GetWindowRect(handle, out var outer)) return;
        var width = bounds.Right - bounds.Left;
        var height = bounds.Bottom - bounds.Top;
        using var whole = new System.Drawing.Bitmap(outer.Right - outer.Left, outer.Bottom - outer.Top);
        using (var graphics = System.Drawing.Graphics.FromImage(whole))
        {
            var deviceContext = graphics.GetHdc();
            try { PrintWindow(handle, deviceContext, RenderFullContent); }
            finally { graphics.ReleaseHdc(deviceContext); }
        }
        // A right-to-left window (Urdu) comes out of PrintWindow mirrored: its window is laid out right to left.
        if (window.FlowDirection == FlowDirection.RightToLeft) whole.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipX);
        var left = window.FlowDirection == FlowDirection.RightToLeft ? outer.Right - bounds.Right : bounds.Left - outer.Left;
        using var bitmap = whole.Clone(new System.Drawing.Rectangle(left, bounds.Top - outer.Top, width, height), whole.PixelFormat);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }
}
