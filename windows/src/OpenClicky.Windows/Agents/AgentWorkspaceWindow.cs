// The team workspace, drawn over the open island's slot. The island window is layered, and a WebView2
// child draws nothing there (the same limit DrawStageWindow documents), so this is an owned opaque
// window with no taskbar button. It is not a second application: it appears only while Team is the
// open island component, and it hides when the island collapses.

using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using OpenClicky.Core.Agents;
using OpenClicky.Core.Companion;
using OpenClicky.Core.Configuration;
using OpenClicky.Core.Localization;
using OpenClicky.Core.Platform;
using OpenClicky.Core.Pointing;
using OpenClicky.Windows.Overlay;

namespace OpenClicky.Windows.Agents;

internal sealed class AgentWorkspaceWindow : Window
{
    private readonly TextBlock status;
    private readonly WebView2 view = new() { Visibility = Visibility.Collapsed };
    private bool navigationStarted;
    private int ensureGeneration;

    public AgentWorkspaceWindow()
    {
        Title = $"{ProductIdentity.Name} team";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Background = System.Windows.Media.Brushes.Black;
        Width = 320;
        Height = 180;
        var root = new Grid();
        status = new TextBlock
        {
            Text = L.T("Starting the team workspace."),
            Foreground = System.Windows.Media.Brushes.White,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16),
            VerticalAlignment = VerticalAlignment.Center,
        };
        root.Children.Add(status);
        root.Children.Add(view);
        Content = root;
        Closed += (_, _) => AgentRuntimeSupervisor.Shared.Changed -= OnRuntimeChanged;
        AgentRuntimeSupervisor.Shared.Changed += OnRuntimeChanged;
    }

    public void Place(IslandModel model, ScreenInfo screen)
    {
        var island = model.Layout.Island;
        const double inset = 10;
        var slot = new ScreenRect(
            island.Left + inset,
            island.Top + model.Layout.BandRowHeight,
            Math.Max(1, island.Width - inset * 2),
            Math.Max(1, island.Height - model.Layout.BandRowHeight - 14));
        if (!IsVisible) Show();
        FloatingWindowSupport.PlaceInPixels(this, screen.DipsToPixels(slot));
    }

    public void EnsureRuntime()
    {
        var generation = ++ensureGeneration;
        _ = ShowRuntimeAsync(generation);
    }

    private async Task ShowRuntimeAsync(int generation)
    {
        try
        {
            var health = await AgentRuntimeSupervisor.Shared.EnsureAsync(CancellationToken.None);
            if (generation != ensureGeneration) return;
            await Dispatcher.InvokeAsync(() => Apply(health));
        }
        catch (Exception error)
        {
            if (generation != ensureGeneration) return;
            await Dispatcher.InvokeAsync(() => status.Text = error.Message);
        }
    }

    private void OnRuntimeChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(OnRuntimeChanged);
            return;
        }
        Apply(AgentRuntimeSupervisor.Shared.Last);
    }

    private void Apply(AgentRuntimeHealth health)
    {
        if (!health.IsOpenMausBot)
        {
            view.Visibility = Visibility.Collapsed;
            status.Text = health.Failure == "no runtime root configured"
                ? L.T("The team workspace is not running on this computer.")
                : string.IsNullOrWhiteSpace(health.Failure) ? L.T("Starting the team workspace.") : health.Failure;
            return;
        }
        status.Text = "";
        view.Visibility = Visibility.Visible;
        if (navigationStarted) return;
        navigationStarted = true;
        _ = NavigateAsync();
    }

    private async Task NavigateAsync()
    {
        var userData = Path.Combine(OpenClickyPaths.AppDataDirectory, "AgentWorkspace");
        Directory.CreateDirectory(userData);
        var environment = await CoreWebView2Environment.CreateAsync(null, userData);
        await view.EnsureCoreWebView2Async(environment);
        var page = view.CoreWebView2;
        page.Settings.IsStatusBarEnabled = false;
        page.Settings.AreBrowserAcceleratorKeysEnabled = false;
        page.NewWindowRequested += (_, args) => args.Handled = true;
        page.NavigationStarting += (_, args) =>
        {
            if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri)) { args.Cancel = true; return; }
            var loopback = uri.Host is "127.0.0.1" or "localhost";
            if (!loopback || uri.Port != AgentRuntimeEndpoints.DefaultPort) args.Cancel = true;
        };
        page.Navigate(AgentRuntimeEndpoints.DefaultBase.AbsoluteUri);
    }
}
