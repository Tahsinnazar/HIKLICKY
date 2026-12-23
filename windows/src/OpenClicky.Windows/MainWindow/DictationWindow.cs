// The window demo still opens the original pages in a Fluent window. The running app hosts the same
// pages in the Island (SettingsSurface). Closing this demo window stops the Settings tour.

using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Dictation;
using HiKlickey.Core.Settings;
using WpfUi = Wpf.Ui.Controls;

namespace HiKlickey.Windows.AppWindow;

public sealed class DictationWindow : WpfUi.FluentWindow, IMainWindowActions
{
    public const string FramePreferenceKey = "HiKlickey.window.frame";

    public static readonly Size MinimumSize = new(860, 560);

    private readonly MainWindowServices services;
    private readonly SettingsSurface surface;
    private readonly MainWindowTheme theme;
    private readonly WpfUi.ImageIcon titleBarIcon = new() { Width = 16, Height = 16 };

    public DictationWindowModel Model => surface.Model;

    public SettingsTourController Tour => surface.Tour;

    /// <summary>True: the close button hides the window (it is reopened later). The demo closes it for real.</summary>
    public bool HidesOnClose { get; set; } = true;

    public DictationWindow(MainWindowServices services)
    {
        this.services = services;
        surface = new SettingsSurface(services);

        Title = ProductIdentity.Name;
        ExtendsContentIntoTitleBar = true;
        WindowBackdropType = WpfUi.WindowBackdropType.Mica;
        WindowCornerPreference = WpfUi.WindowCornerPreference.Round;
        MinWidth = MinimumSize.Width;
        MinHeight = MinimumSize.Height;
        theme = MainWindowTheme.Install(this, services.Settings);
        RestoreFrame();

        var titleBar = new WpfUi.TitleBar
        {
            Title = ProductIdentity.Name,
            Icon = titleBarIcon,
        };
        void ShowAppIcon()
        {
            Icon = HiKlickeyMarkDrawing.AppIconBitmap(64, services.Settings.AppIconColor);
            titleBarIcon.Source = HiKlickeyMarkDrawing.AppIconImage(services.Settings.AppIconColor);
        }
        ShowAppIcon();
        services.Settings.PropertyChanged += (_, arguments) =>
        {
            if (arguments.PropertyName == nameof(DictationSettings.AppIconColor)) Dispatcher.BeginInvoke(ShowAppIcon);
        };

        var root = new System.Windows.Controls.Grid();
        root.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(titleBar);
        System.Windows.Controls.Grid.SetRow(surface, 1);
        root.Children.Add(surface);
        Content = root;
        if (HiKlickey.Core.Localization.L.IsRightToLeft)
        {
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = Theme.DS.Fonts.Ui;
        }

        Closing += OnClosing;
    }

    public void Open(DictationSection? section = null, DictationSettingsPage? settingsPage = null)
    {
        surface.Open(section, settingsPage);
        if (!IsVisible) base.Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        System.Windows.Input.Keyboard.ClearFocus();
    }

    public void ShowSettings(DictationSettingsPage page) => Open(settingsPage: page);

    public void ShowSection(DictationSection section) => Open(section: section);

    public void Navigate(DictationDestination destination) => surface.Navigate(destination);

    public void StartSettingsTour()
    {
        if (!IsVisible) base.Show();
        surface.StartSettingsTour();
    }

    public Window OwnerWindow => this;

    public static ImageSource SidebarIcon(string glyph, string tintHex) => SettingsSurface.SidebarIcon(glyph, tintHex);

    public static Size StartingSize
    {
        get
        {
            var room = SystemParameters.WorkArea;
            return new Size(Math.Min(1040, room.Width - 40), Math.Min(880, room.Height - 40));
        }
    }

    private void OnClosing(object? sender, CancelEventArgs arguments)
    {
        Tour.Stop();
        SaveFrame();
        if (HidesOnClose)
        {
            arguments.Cancel = true;
            Hide();
        }
    }

    private void RestoreFrame()
    {
        var starting = StartingSize;
        Width = starting.Width;
        Height = starting.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var stored = services.Preferences.GetString(FramePreferenceKey)?.Split(',');
        if (stored is not { Length: 4 }) return;
        var numbers = stored.Select(part => double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : double.NaN).ToArray();
        if (numbers.Any(double.IsNaN)) return;
        var frame = new Rect(numbers[0], numbers[1], Math.Max(MinimumSize.Width, numbers[2]), Math.Max(MinimumSize.Height, numbers[3]));
        var desktop = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var visiblePart = Rect.Intersect(frame, desktop);
        if (visiblePart.IsEmpty || visiblePart.Width < 200 || visiblePart.Height < 120) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = frame.X;
        Top = frame.Y;
        Width = frame.Width;
        Height = frame.Height;
    }

    private void SaveFrame()
    {
        var frame = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        if (frame.IsEmpty || double.IsInfinity(frame.Width)) return;
        services.Preferences.Set(FramePreferenceKey, string.Join(",", new[] { frame.X, frame.Y, frame.Width, frame.Height }
            .Select(number => Math.Round(number).ToString(CultureInfo.InvariantCulture))));
    }
}
