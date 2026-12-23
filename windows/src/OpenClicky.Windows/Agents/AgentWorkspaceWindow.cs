// Composition paints into WPF's visual tree, unlike the HWND-based WebView2. Keep this visual
// attached even when the Island replaces its other content so the page and its stores survive.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using HiKlickey.Core.Agents;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Localization;
using HiKlickey.Windows.Overlay;

namespace HiKlickey.Windows.Agents;

internal sealed class AgentWorkspaceView : Grid, IDisposable
{
    private readonly Uri endpoint;
    private readonly Func<CancellationToken, Task<AgentRuntimeHealth>> ensureRuntime;
    private readonly CancellationTokenSource lifetime = new();
    private readonly WebView2CompositionControl view = new();
    private readonly TextBlock status = new()
    {
        Foreground = Brushes.White, FontSize = 14, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(16), TextAlignment = TextAlignment.Center,
    };
    private readonly Button retry = new() { Content = L.T("Retry"), Padding = new Thickness(16, 6, 16, 6), HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Grid notice = new() { Background = new SolidColorBrush(Color.FromRgb(24, 24, 26)) };
    private bool starting;
    private bool configured;
    private bool navigated;
    private bool disposed;
    internal CoreWebView2? Page => view.CoreWebView2;
    internal event Action? BackRequested;

    public AgentWorkspaceView() : this(AgentRuntimeEndpoints.DefaultBase, AgentRuntimeSupervisor.Shared.EnsureAsync) { }

    internal AgentWorkspaceView(Uri endpoint, Func<CancellationToken, Task<AgentRuntimeHealth>> ensureRuntime)
    {
        this.endpoint = endpoint;
        this.ensureRuntime = ensureRuntime;
        Visibility = Visibility.Collapsed;
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(status);
        stack.Children.Add(retry);
        notice.Children.Add(stack);
        Children.Add(view);
        Children.Add(notice);
        SizeChanged += (_, _) => Clip = new RectangleGeometry(new Rect(RenderSize), 16, 16);
        retry.Click += (_, _) => _ = StartAsync();
        Loaded += (_, _) => { if (IsVisible) _ = StartAsync(); };
    }

    internal void Reveal()
    {
        Visibility = Visibility.Visible;
        if (IsLoaded) _ = StartAsync();
        if (navigated && Window.GetWindow(this)?.IsActive == true) view.Focus();
    }

    private async Task StartAsync()
    {
        if (disposed || starting) return;
        starting = true;
        if (!navigated || notice.IsVisible)
        {
            status.Text = L.T("Starting the team workspace.");
            retry.Visibility = Visibility.Collapsed;
            notice.Visibility = Visibility.Visible;
        }
        try
        {
            var health = await ensureRuntime(lifetime.Token);
            if (disposed) return;
            if (!health.IsOpenKlickyBot)
            {
                Fail(L.T("The team workspace is not running on this computer."));
                return;
            }
            // Recheck the supervised process on reveal, but let the retained client reconnect
            // without losing its conversation, scroll position or unsent draft.
            if (navigated)
            {
                starting = false;
                notice.Visibility = Visibility.Collapsed;
                return;
            }
            if (!configured)
            {
                var userData = Path.Combine(HiKlickeyPaths.AppDataDirectory, "AgentWorkspace");
                Directory.CreateDirectory(userData);
                var environment = await CoreWebView2Environment.CreateAsync(null, userData);
                if (disposed) return;
                await view.EnsureCoreWebView2Async(environment);
                if (disposed) return;
                var page = view.CoreWebView2;
                page.Settings.IsStatusBarEnabled = false;
                page.Settings.AreBrowserAcceleratorKeysEnabled = false;
                page.NewWindowRequested += (_, args) => args.Handled = true;
                page.NavigationStarting += (_, args) =>
                    args.Cancel = !AgentRuntimeEndpoints.IsWorkspaceOrigin(endpoint, args.Uri);
                page.WebMessageReceived += (_, args) =>
                {
                    if (!disposed && IsVisible && AgentRuntimeEndpoints.IsWorkspaceOrigin(endpoint, args.Source) &&
                        args.WebMessageAsJson == "\"hiklicky.island.back.v1\"") BackRequested?.Invoke();
                };
                page.NavigationCompleted += (_, args) =>
                {
                    if (disposed || args.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
                    if (!args.IsSuccess || args.HttpStatusCode >= 400)
                    {
                        navigated = false;
                        Fail(L.T("The team workspace is not running on this computer."));
                        return;
                    }
                    navigated = true;
                    starting = false;
                    SyncMotion();
                    notice.Visibility = Visibility.Collapsed;
                    if (IsVisible && Window.GetWindow(this)?.IsActive == true) view.Focus();
                };
                await page.AddScriptToExecuteOnDocumentCreatedAsync($$"""
                    (() => {
                      if (window !== window.top) return;
                      const mark = () => {
                        if (!document.documentElement) return false;
                        document.documentElement.dataset.hiklickyIsland = "true";
                        document.documentElement.dataset.hiklickyReduceMotion = "{{(IslandMotion.Reduced ? "true" : "false")}}";
                        return true;
                      };
                      if (!mark()) {
                        const observer = new MutationObserver(() => { if (mark()) observer.disconnect(); });
                        observer.observe(document, { childList: true });
                      }
                    })();
                    """);
                configured = true;
            }
            if (!disposed) view.CoreWebView2.Navigate(endpoint.AbsoluteUri);
        }
        catch (Exception error)
        {
            if (disposed) return;
            AppLog.Write($"team workspace: {error.GetType().Name} ({error.HResult:X})");
            Fail(L.T("The team workspace is not running on this computer."));
        }
    }

    private void Fail(string message)
    {
        starting = false;
        status.Text = message;
        retry.Visibility = Visibility.Visible;
        notice.Visibility = Visibility.Visible;
    }

    internal async void SyncMotion()
    {
        if (disposed || !navigated) return;
        try
        {
            var reduced = IslandMotion.Reduced ? "true" : "false";
            await view.CoreWebView2.ExecuteScriptAsync($"document.documentElement.dataset.hiklickyReduceMotion = '{reduced}'");
        }
        catch (Exception error)
        {
            if (!disposed) AppLog.Write($"team motion: {error.GetType().Name}");
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        lifetime.Cancel();
        view.Dispose();
        lifetime.Dispose();
    }
}
