using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using HiKlickey.Windows.Overlay;
using HiKlickey.Windows.Theme;

namespace HiKlickey.Windows.AppWindow;

/// <summary>Reference switch: 34×20 track, 16 thumb, 180 ms travel, 44×32 hit area.</summary>
internal sealed class SettingsSwitch : Border
{
    private readonly Border track = new()
    {
        Width = 34,
        Height = 20,
        CornerRadius = new CornerRadius(10),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Ellipse thumb = new()
    {
        Width = 16,
        Height = 16,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(2, 0, 0, 0),
    };
    private readonly TranslateTransform travel = new();
    private bool isOn;
    private readonly Action<bool> onChange;

    public SettingsSwitch(bool isOn, Action<bool> onChange, bool isEnabled)
    {
        this.onChange = onChange;
        this.isOn = isOn;
        MinWidth = 44;
        MinHeight = 32;
        Width = 44;
        Height = 32;
        Background = Brushes.Transparent;
        Cursor = isEnabled ? Cursors.Hand : Cursors.Arrow;
        Focusable = isEnabled;
        IsEnabled = isEnabled;
        Opacity = isEnabled ? 1 : 0.4;
        thumb.RenderTransform = travel;
        var host = new Grid { Width = 34, Height = 20 };
        host.Children.Add(track);
        host.Children.Add(thumb);
        Child = host;
        AutomationProperties.SetName(this, "switch");
        Restyle(animate: false);
        MouseLeftButtonUp += (_, args) =>
        {
            if (!IsEnabled) return;
            args.Handled = true;
            Toggle();
        };
        KeyDown += (_, args) =>
        {
            if (!IsEnabled) return;
            if (args.Key is Key.Space or Key.Enter)
            {
                args.Handled = true;
                Toggle();
            }
        };
        GotKeyboardFocus += (_, _) =>
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x84, 0xFE));
            BorderThickness = new Thickness(2);
        };
        LostKeyboardFocus += (_, _) => BorderThickness = new Thickness(0);
    }

    private void Toggle()
    {
        isOn = !isOn;
        Restyle(animate: true);
        onChange(isOn);
    }

    private void Restyle(bool animate)
    {
        track.Background = isOn ? Brushes.White : new SolidColorBrush(Color.FromArgb(0x13, 0xFF, 0xFF, 0xFF));
        thumb.Fill = isOn ? Brushes.Black : Brushes.White;
        var target = isOn ? 14 : 0;
        if (!animate || IslandMotion.Reduced)
        {
            travel.X = target;
            return;
        }
        travel.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        });
        AutomationProperties.SetItemStatus(this, isOn ? "checked" : "unchecked");
    }
}
