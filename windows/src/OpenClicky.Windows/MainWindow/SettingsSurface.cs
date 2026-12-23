// The original settings and dictation pages, without a window of their own. DictationWindow still
// hosts this surface for the window demo. The Island hosts the same surface so Settings, Your words
// and How it writes expand from the island instead of opening a second application window.

using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HiKlickey.Core.Configuration;
using HiKlickey.Core.Dictation;
using HiKlickey.Core.Settings;
using WpfUi = Wpf.Ui.Controls;
using HiKlickey.Core.Localization;
using HiKlickey.Windows.Theme;

namespace HiKlickey.Windows.AppWindow;

public sealed class SettingsSurface : UserControl, IMainWindowActions
{
    private readonly MainWindowServices services;
    private readonly SettingsCatalog catalog;
    private readonly SettingsRowFactory rowFactory;
    private readonly AppIconCache icons;
    private readonly WpfUi.NavigationView navigation;
    private readonly WpfUi.TextBox searchBox;
    private readonly Dictionary<DictationDestination, WpfUi.NavigationViewItem> sidebarItems = [];
    private readonly Dictionary<DictationDestination, WpfUi.NavigationViewItem> sectionItems = [];
    private readonly List<(SettingsReferenceCatalog.Entry Entry, WpfUi.NavigationViewItem Item)> referenceItems = [];
    private readonly ContentControl footerAccount = new() { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly ContentControl contentHost = new() { Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly Grid pageArea = new();
    private readonly Grid layers = new();
    private readonly WpfUi.Button backButton;
    private readonly WpfUi.Button appearanceButton;
    private IReadOnlyList<string> shownItemIds = [];
    private string shownKey = "";

    public DictationWindowModel Model { get; } = new();

    public SettingsTourController Tour { get; }

    public SettingsSurface(MainWindowServices services)
    {
        this.services = services;
        // NavigationView needs its template (including the content presenter) on its first layout.
        // The transparent Island deliberately has no Fluent window resources.
        MainWindowTheme.InstallForSurface(this, services.Settings).AddScope(pageArea);
        SetResourceReference(BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        catalog = new SettingsCatalog(services.Settings);
        icons = new AppIconCache(services.FrontmostApp);
        rowFactory = new SettingsRowFactory(services, this);
        Tour = new SettingsTourController(services.Preferences, services.TourPointer, services.TourNarrator);

        searchBox = new WpfUi.TextBox
        {
            PlaceholderText = L.T("Search settings"),
            IconPlacement = WpfUi.ElementPlacement.Left,
            ClearButtonEnabled = true,
            Margin = new Thickness(8, 4, 8, 8),
        };
        Ui.AutomationProperties(searchBox, L.T("Search settings"));
        searchBox.TextChanged += (_, _) => Model.SearchText = searchBox.Text;

        navigation = new WpfUi.NavigationView
        {
            PaneDisplayMode = WpfUi.NavigationViewPaneDisplayMode.Left,
            IsBackButtonVisible = WpfUi.NavigationViewBackButtonVisible.Collapsed,
            IsPaneToggleVisible = false,
            OpenPaneLength = 272,
            PaneHeader = SearchHeader(searchBox),
            PaneFooter = SidebarFooter(),
            FrameMargin = new Thickness(0),
            TransitionDuration = 0,
        };
        foreach (var destination in DictationDestination.SidebarOrder)
        {
            var item = SidebarItem(destination);
            sidebarItems[destination] = item;
            navigation.MenuItems.Add(item);
            foreach (var section in SettingsLayout.SectionsOf(destination.SidebarPage))
            {
                var sectionDestination = DictationDestination.Of(destination.SidebarPage, section.Title!);
                var sectionItem = SectionItem(sectionDestination);
                sectionItems[sectionDestination] = sectionItem;
                navigation.MenuItems.Add(sectionItem);
            }
        }
        foreach (var entry in SettingsReferenceCatalog.All)
        {
            var item = SidebarItem(entry.Destination);
            item.Content = entry.Name;
            item.Click += (_, _) =>
            {
                Model.Select(entry.Destination);
                if (!string.IsNullOrEmpty(entry.Search))
                {
                    searchBox.Text = entry.Search;
                    Model.SearchText = entry.Search;
                }
            };
            referenceItems.Add((entry, item));
            navigation.MenuItems.Add(item);
        }

        backButton = ToolbarButton("back", L.T("Back"), () =>
        {
            if (Model.IsSearching) Model.SearchText = "";
            else if (Model.CanGoBack) Model.GoBack();
            else if (OwnerWindow is Island.IslandWindow island) island.Model.LeaveSettings();
        });
        backButton.HorizontalAlignment = HorizontalAlignment.Left;
        appearanceButton = ToolbarButton(AppearanceLucide(services.Settings.Appearance), L.T("Appearance"), ShowAppearanceMenu);
        appearanceButton.HorizontalAlignment = HorizontalAlignment.Right;
        var toolbar = new Grid { Margin = new Thickness(28, 2, 28, 0) };
        toolbar.Children.Add(backButton);
        toolbar.Children.Add(appearanceButton);
        pageArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        pageArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        pageArea.Children.Add(toolbar);
        Grid.SetRow(contentHost, 1);
        pageArea.Children.Add(contentHost);
        UpdateToolbar();
        services.Settings.PropertyChanged += (_, arguments) =>
        {
            if (arguments.PropertyName == nameof(DictationSettings.Appearance)) Dispatcher.BeginInvoke(UpdateToolbar);
        };

        navigation.Loaded += AttachPage;
        void AttachPage(object sender, RoutedEventArgs args)
        {
            navigation.Loaded -= AttachPage;
            navigation.ReplaceContent(pageArea, null);
            UpdateSidebarSelection();
        }

        layers.Children.Add(navigation);
        Content = layers;
        if (L.IsRightToLeft)
        {
            FlowDirection = FlowDirection.RightToLeft;
            FontFamily = Theme.DS.Fonts.Ui;
        }

        Model.PropertyChanged += OnModelChanged;
        services.Settings.PropertyChanged += (_, _) => Dispatcher.BeginInvoke(RefreshIfRowsChanged);
        void OnShellChanged() => Dispatcher.BeginInvoke(() => { RefreshIfRowsChanged(); RenderFooterAccount(); });
        HiKlickeyConfiguration.SettingsChanged += OnShellChanged;
        ShellSettingsRevision.Changed += OnShellChanged;
        services.Auth.PropertyChanged += (_, _) => Dispatcher.BeginInvoke(RenderFooterAccount);

        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) =>
        {
            UpdateToolbar();
            if (TopSheet is { } sheet && !sheet.IsKeyboardFocusWithin) sheet.Focus();
        };
        Focusable = true;
        RenderFooterAccount();
        Render();
    }

    public void Open(DictationSection? section = null, DictationSettingsPage? settingsPage = null)
    {
        if (HasSheet) return; // Reopen the pending editor before accepting another destination.
        Model.Open(section, settingsPage);
        Keyboard.ClearFocus();
        if (Tour.ShouldStartOnItsOwn(Model, services.Companion.IsWelcomeTourDone)) StartSettingsTour();
    }

    public void ShowSettings(DictationSettingsPage page) => Open(settingsPage: page);

    public void ShowSection(DictationSection section) => Open(section: section);

    public void Navigate(DictationDestination destination) => Model.Push(destination);

    public void StartSettingsTour()
    {
        if (Tour.IsRunning) return;
        _ = Tour.Start(Model);
    }

    public Window OwnerWindow => Window.GetWindow(this)
        ?? throw new InvalidOperationException("The settings surface is not in a window.");

    internal SettingsSheet? TopSheet => layers.Children[^1] is Grid { Tag: SettingsSheet sheet } ? sheet : null;
    internal bool HasSheet => TopSheet is not null;

    internal Action PresentSheet(SettingsSheet sheet)
    {
        var previous = layers.Children[^1];
        var focused = Keyboard.FocusedElement as UIElement;
        var card = new Border
        {
            CornerRadius = new CornerRadius(14), Child = sheet, MaxWidth = sheet.MaxWidth,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16),
        };
        card.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        var shade = new Grid { Background = new SolidColorBrush(Color.FromArgb(136, 0, 0, 0)), Tag = sheet };
        shade.Children.Add(card);
        previous.IsEnabled = false;
        layers.Children.Add(shade);
        sheet.Focus();
        return () =>
        {
            var wasTop = TopSheet == sheet;
            layers.Children.Remove(shade);
            if (!wasTop) return;
            layers.Children[^1].IsEnabled = true;
            if (focused is { IsVisible: true, IsEnabled: true }) focused.Focus();
            else if (IsVisible) ((UIElement?)TopSheet ?? this).Focus();
        };
    }

    /// <summary>Detach from the previous parent so the same surface can move into the island or the demo window.</summary>
    public void DetachFromParent()
    {
        switch (Parent)
        {
            case Panel panel:
                panel.Children.Remove(this);
                break;
            case ContentControl host:
                host.Content = null;
                break;
            case Decorator decorator:
                decorator.Child = null;
                break;
        }
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs arguments)
    {
        if (arguments.PropertyName is nameof(DictationWindowModel.Destination) or nameof(DictationWindowModel.SearchText))
        {
            if (arguments.PropertyName == nameof(DictationWindowModel.Destination) || searchBox.Text != Model.SearchText)
            {
                if (searchBox.Text != Model.SearchText) searchBox.Text = Model.SearchText;
            }
            Render();
        }
        if (arguments.PropertyName is nameof(DictationWindowModel.CanGoBack) or nameof(DictationWindowModel.SearchText)) UpdateToolbar();
    }

    private static WpfUi.Button ToolbarButton(string lucideKey, string label, Action onClick)
    {
        var button = new WpfUi.Button
        {
            Content = LucideIcon.Create(lucideKey, 17, Brushes.White),
            Appearance = WpfUi.ControlAppearance.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(9, 6, 9, 6),
            Cursor = Cursors.Hand,
            ToolTip = label,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Ui.AutomationProperties(button, label);
        button.Click += (_, _) => onClick();
        return button;
    }

    private static string AppearanceLucide(DictationAppearance appearance) => appearance switch
    {
        DictationAppearance.Light => "sun",
        DictationAppearance.Dark => "moon",
        _ => "auto",
    };

    private void UpdateToolbar()
    {
        var canGoBack = Window.GetWindow(this) is Island.IslandWindow || (Model.CanGoBack && !Model.IsSearching);
        backButton.Visibility = canGoBack ? Visibility.Visible : Visibility.Hidden;
        appearanceButton.Content = LucideIcon.Create(AppearanceLucide(services.Settings.Appearance), 17, Brushes.White);
        appearanceButton.ToolTip = L.F("Appearance: {0}", AppearanceTitle(services.Settings.Appearance));
    }

    private static string AppearanceTitle(DictationAppearance appearance) => appearance switch
    {
        DictationAppearance.Light => L.T("Light"),
        DictationAppearance.Dark => L.T("Dark"),
        _ => L.T("Auto"),
    };

    private void ShowAppearanceMenu()
    {
        var menu = new ContextMenu { PlacementTarget = appearanceButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var appearance in new[] { DictationAppearance.Light, DictationAppearance.Dark, DictationAppearance.System })
        {
            var item = new MenuItem
            {
                Header = AppearanceTitle(appearance),
                IsCheckable = true,
                IsChecked = services.Settings.Appearance == appearance,
                Icon = LucideIcon.Create(AppearanceLucide(appearance), 17, Brushes.White),
            };
            var chosen = appearance;
            item.Click += (_, _) => services.Settings.Appearance = chosen;
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    private IReadOnlyList<string> CurrentItemIds()
    {
        if (Model.IsSearching) return catalog.SearchMatches(Model.TrimmedSearchText).Select(item => item.Id).ToList();
        return Model.Destination.Page is { } page ? ShownItems(page, Model.Destination.PageSection).Select(item => item.Id).ToList() : [];
    }

    private IReadOnlyList<SettingsItem> ShownItems(DictationSettingsPage page, string? pageSection) =>
        pageSection is null ? catalog.PageItems(page) : [.. catalog.PageItems(page).Where(item => item.Section == pageSection)];

    private static DictationDestination? NextSection(DictationDestination destination)
    {
        if (destination.Page is not { } page || destination.PageSection is not { } pageSection) return null;
        var sections = SettingsLayout.SectionsOf(page);
        var index = sections.ToList().FindIndex(section => section.Title == pageSection);
        return index >= 0 && index + 1 < sections.Count ? DictationDestination.Of(page, sections[index + 1].Title!) : null;
    }

    private void RefreshIfRowsChanged()
    {
        if (Model.Destination.Section is not null && !Model.IsSearching) return;
        if (CurrentItemIds().SequenceEqual(shownItemIds)) return;
        var offset = (contentHost.Content as ScrollViewer)?.VerticalOffset ?? 0;
        Render(force: true);
        if (contentHost.Content is ScrollViewer scroller)
        {
            scroller.Dispatcher.BeginInvoke(() => scroller.ScrollToVerticalOffset(offset), System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void Render(bool force = false)
    {
        var key = Model.IsSearching ? "search:" + Model.TrimmedSearchText : Model.Destination.ToString();
        if (!force && key == shownKey && contentHost.Content is not null) return;
        shownKey = key;
        shownItemIds = CurrentItemIds();
        if (Model.IsSearching)
        {
            var query = Model.TrimmedSearchText;
            var matches = catalog.SearchMatches(query);
            contentHost.Content = new SettingsFormView(L.T("Search Results"), SettingsSectionGroup.SearchResultGroups(matches, query),
                item => rowFactory.Build(item, query), L.F("No settings match “{0}”.", query));
        }
        else if (Model.Destination.Page is { } sectionedPage && Model.Destination.PageSection is { } pageSection)
        {
            var sections = SettingsLayout.SectionsOf(sectionedPage);
            var section = sections.First(group => group.Title == pageSection);
            var next = NextSection(Model.Destination);
            contentHost.Content = new SettingsFormView(pageSection, SettingsSectionGroup.Groups(ShownItems(sectionedPage, pageSection), _ => ""),
                item => rowFactory.Build(item, ""), page: sectionedPage,
                section: new SettingsFormView.SectionLook(pageSection, section.Intro ?? "",
                    L.F("Section {0} of {1}", sections.ToList().FindIndex(each => each.Title == pageSection) + 1, sections.Count),
                    next?.PageSection, next is null ? null : () => Model.Select(next)));
        }
        else if (Model.Destination.Page is { } page)
        {
            contentHost.Content = new SettingsFormView(page.Title(), SettingsSectionGroup.Groups(catalog.PageItems(page), foldsAdvanced: true),
                item => rowFactory.Build(item, ""), page: page);
        }
        else if (Model.Destination.Section == DictationSection.Words)
        {
            contentHost.Content = new WordsPageView(services, Model, this, icons);
        }
        else
        {
            contentHost.Content = new WritingPageView(services, this, icons);
        }
        UpdateSidebarSelection();
    }

    private void UpdateSidebarSelection()
    {
        var matches = Model.IsSearching ? catalog.SearchMatches(Model.TrimmedSearchText) : [];
        foreach (var (destination, item) in sidebarItems)
        {
            var isCurrent = !Model.IsSearching && destination.SidebarPage == Model.Destination.SidebarPage && Model.Destination.PageSection is null;
            if (isCurrent) item.Activate(navigation);
            else item.Deactivate(navigation);
            var hasMatch = matches.Any(match => match.Page.SidebarPage() == destination.SidebarPage);
            item.Opacity = Model.IsSearching && !hasMatch ? 0.35 : 1;
            item.FontWeight = destination.SidebarPage == Model.Destination.SidebarPage && !Model.IsSearching ? FontWeights.SemiBold : FontWeights.Normal;
        }
        foreach (var (destination, item) in sectionItems)
        {
            var hasMatch = matches.Any(match => match.Page == destination.Page && match.Section == destination.PageSection);
            item.Visibility = Model.IsSearching ? (hasMatch ? Visibility.Visible : Visibility.Collapsed)
                : destination.SidebarPage == Model.Destination.SidebarPage ? Visibility.Visible : Visibility.Collapsed;
            if (!Model.IsSearching && destination == Model.Destination) item.Activate(navigation);
            else item.Deactivate(navigation);
        }
    }

    private WpfUi.NavigationViewItem SidebarItem(DictationDestination destination)
    {
        var page = destination.SidebarPage;
        var item = new WpfUi.NavigationViewItem
        {
            Content = NavLabel(LucideFor(page), destination.Title),
            Cursor = Cursors.Hand,
        };
        Ui.AutomationProperties(item, destination.Title);
        item.Click += (_, _) => Model.Select(destination);
        TourTarget.Attach(item, SettingsTourTargets.SidebarTargetId(destination));
        return item;
    }

    private WpfUi.NavigationViewItem SectionItem(DictationDestination destination)
    {
        var item = new WpfUi.NavigationViewItem
        {
            Content = NavLabel(LucideForSection(destination.PageSection), destination.Title),
            Cursor = Cursors.Hand,
            Margin = new Thickness(30, 0, 0, 0),
            FontSize = 13,
            Visibility = Visibility.Collapsed,
        };
        Ui.AutomationProperties(item, $"{destination.SidebarPage.Title()}: {destination.Title}");
        item.Click += (_, _) => Model.Select(destination);
        TourTarget.Attach(item, SettingsTourTargets.SidebarTargetId(destination));
        return item;
    }

    private static UIElement SearchHeader(WpfUi.TextBox searchBox)
    {
        var row = new DockPanel { Margin = new Thickness(8, 4, 8, 8), LastChildFill = true };
        var icon = LucideIcon.Create("search", 17, Brushes.White);
        icon.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(icon, Dock.Left);
        row.Children.Add(icon);
        searchBox.Margin = new Thickness(0);
        row.Children.Add(searchBox);
        return row;
    }

    private static UIElement NavLabel(string lucideKey, string title)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = LucideIcon.Create(lucideKey, 17, Brushes.White);
        icon.Margin = new Thickness(0, 0, 11, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(icon);
        row.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    private static string LucideFor(DictationSettingsPage page) => page switch
    {
        DictationSettingsPage.Dictation => "mic",
        DictationSettingsPage.Clicky => "chat",
        DictationSettingsPage.Island => "stack",
        DictationSettingsPage.Account => "key",
        DictationSettingsPage.Privacy => "shield",
        DictationSettingsPage.General => "gear",
        DictationSettingsPage.Orb => "mic",
        _ => "calendar",
    };

    private static string LucideForSection(string? pageSection) => pageSection switch
    {
        "Talking" => "mic",
        "How it answers" => "chat",
        "Hands-free" => "head",
        "Pointer" => "pointer",
        "Drawings" => "pen",
        "Your models" => "screen",
        "More" => "more",
        _ => "grid",
    };

    public static ImageSource SidebarIcon(string glyph, string tintHex)
    {
        var tint = (Color)ColorConverter.ConvertFromString(tintHex);
        var lighter = Color.FromRgb((byte)Math.Min(255, tint.R + 28), (byte)Math.Min(255, tint.G + 28), (byte)Math.Min(255, tint.B + 28));
        var group = new DrawingGroup();
        var gradient = new LinearGradientBrush(lighter, tint, 90);
        group.Children.Add(new GeometryDrawing(gradient, null, new RectangleGeometry(new Rect(0, 0, 20, 20), 5, 5)));
        Geometry symbol;
        if (glyph.Length == 0)
        {
            symbol = new RectangleGeometry(new Rect(4.5, 7, 11, 6), 3, 3);
        }
        else
        {
            var text = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                11.5, Brushes.White, 2.0);
            var geometry = text.BuildGeometry(new Point(0, 0));
            var bounds = geometry.Bounds;
            geometry.Transform = new TranslateTransform(10 - bounds.X - bounds.Width / 2, 10 - bounds.Y - bounds.Height / 2);
            symbol = geometry;
        }
        group.Children.Add(new GeometryDrawing(Brushes.White, null, symbol));
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private StackPanel SidebarFooter()
    {
        var footer = new StackPanel { Margin = new Thickness(4, 0, 4, 4) };
        var divider = new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4) };
        divider.SetResourceReference(Border.BackgroundProperty, SettingsLook.Divider);
        footer.Children.Add(divider);
        var incognitoRow = new LiveContent(() =>
        {
            var row = new DockPanel { Margin = new Thickness(12, 4, 8, 4) };
            var toggle = Ui.Toggle(services.Settings.Incognito, isOn => services.Settings.Incognito = isOn);
            DockPanel.SetDock(toggle, Dock.Right);
            row.Children.Add(toggle);
            var label = Ui.Text(L.T("Incognito"), 14, SettingsLook.TextPrimary, wrap: false);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(label);
            row.ToolTip = services.Settings.Incognito ? L.T("Incognito is on: takes paste but are not saved.") : L.T("Incognito is off: takes are saved to history on this PC.");
            return row;
        }, Changes.Of(services.Settings, nameof(DictationSettings.Incognito)));
        footer.Children.Add(incognitoRow);
        var secondDivider = new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4) };
        secondDivider.SetResourceReference(Border.BackgroundProperty, SettingsLook.Divider);
        footer.Children.Add(secondDivider);
        footer.Children.Add(footerAccount);
        return footer;
    }

    private void RenderFooterAccount()
    {
        var auth = services.Auth;
        var name = AccountRows.AccountName(auth.AccountEmail, WindowsUserName.FullName);
        var text = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(Ui.Text(name, 14, SettingsLook.TextPrimary, FontWeights.Medium, wrap: false));
        text.Children.Add(Ui.Text(AccountRows.AccountStanding(auth.AccountEmail is not null, auth.IsGuestWithoutEmail), SettingsLook.CaptionSize, SettingsLook.TextSecondary, wrap: false));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 6, 10, 6) };
        row.Children.Add(AccountProfileRow.Avatar(AccountRows.AccountInitial(name), auth.AccountEmail is not null, 30));
        row.Children.Add(text);
        var button = new WpfUi.Button
        {
            Content = row,
            Appearance = WpfUi.ControlAppearance.Transparent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = L.T("Account"),
        };
        button.Click += (_, _) => Model.Select(DictationSettingsPage.Account);
        footerAccount.Content = button;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs arguments)
    {
        if (HasSheet) return;
        if (arguments.Key == Key.OemComma && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Model.Select(DictationSettingsPage.General);
            arguments.Handled = true;
        }
        else if (arguments.Key == Key.Escape && Tour.IsRunning)
        {
            Tour.Stop();
            arguments.Handled = true;
        }
        else if (arguments.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            searchBox.Focus();
            arguments.Handled = true;
        }
    }
}
