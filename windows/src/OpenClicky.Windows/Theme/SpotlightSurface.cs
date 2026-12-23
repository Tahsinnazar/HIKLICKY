//
//  SpotlightSurface.cs — React Bits Spotlight Card interaction for WPF settings and Island surfaces.
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using HiKlickey.Core.Theme;
using HiKlickey.Windows.AppWindow;

namespace HiKlickey.Windows.Theme;

public enum SpotlightSurfaceKind
{
    Row,
    Section,
    Featured,
}

/// <summary>Matte charcoal card with a pointer-driven radial highlight (no shared mutable brushes).</summary>
public sealed class SpotlightSurface : Grid
{
    private readonly Border chrome;
    private readonly Rectangle light;
    private readonly RadialGradientBrush lightBrush;
    private readonly ContentPresenter body;
    private bool pointerInside;
    private bool animating;
    private double targetPresence;
    private double presence;
    private Point targetPoint;
    private Point smoothPoint;
    private readonly bool reduceMotion;

    private SpotlightSurface(UIElement content, SpotlightSurfaceKind kind, bool isDark, Thickness? paddingOverride)
    {
        reduceMotion = SystemParameters.ClientAreaAnimation == false;
        ClipToBounds = true;
        var radius = kind switch
        {
            SpotlightSurfaceKind.Featured => SpotlightTokens.Radius.Featured,
            SpotlightSurfaceKind.Section => SpotlightTokens.Radius.Section,
            _ => SpotlightTokens.Radius.Section,
        };
        var padding = paddingOverride ?? kind switch
        {
            SpotlightSurfaceKind.Featured => new Thickness(30),
            SpotlightSurfaceKind.Section => new Thickness(18),
            _ => new Thickness(16, 10, 16, 10),
        };
        var card = isDark ? SpotlightTokens.Dark.Card : SpotlightTokens.Light.Card;
        var hairline = isDark ? SpotlightTokens.Dark.Hairline : SpotlightTokens.Light.Hairline;
        chrome = new Border
        {
            Background = DS.Brush(DS.Hex(card)),
            BorderBrush = DS.Brush(DS.Hex(hairline)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(radius),
        };
        lightBrush = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.5, 0.5),
            Center = new Point(0.5, 0.5),
            RadiusX = 1,
            RadiusY = 1,
            MappingMode = BrushMappingMode.Absolute,
            Opacity = isDark ? SpotlightTokens.Dark.SpotlightIntensity : SpotlightTokens.Light.SpotlightIntensity,
        };
        var highlight = isDark ? Colors.White : Color.FromRgb(24, 24, 27);
        lightBrush.GradientStops.Add(new GradientStop(highlight, 0));
        lightBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, highlight.R, highlight.G, highlight.B), 1));
        light = new Rectangle
        {
            Fill = lightBrush,
            IsHitTestVisible = false,
            RadiusX = radius,
            RadiusY = radius,
            Opacity = 0,
        };
        body = new ContentPresenter { Content = content, Margin = padding };
        Children.Add(chrome);
        Children.Add(light);
        Children.Add(body);

        if (kind == SpotlightSurfaceKind.Row) MinHeight = 52;
        MouseEnter += (_, _) => { pointerInside = true; Wake(); };
        MouseLeave += (_, _) => { pointerInside = false; targetPresence = 0; Wake(); };
        MouseMove += OnMouseMove;
        IsVisibleChanged += (_, _) => { if (!IsVisible) Stop(); };
        Unloaded += (_, _) => Stop();
    }

    public static bool TryUnwrapRowHost(Border host, out UIElement content)
    {
        if (host.Child is SpotlightSurface surface && surface.body.Content is UIElement inner)
        {
            content = inner;
            return true;
        }
        content = host;
        return false;
    }

    public static Border Wrap(UIElement content, SpotlightSurfaceKind kind = SpotlightSurfaceKind.Row, bool? isDark = null, Thickness? padding = null)
    {
        var dark = isDark ?? MainWindowTheme.SystemUsesDarkTheme();
        var surface = new SpotlightSurface(content, kind, dark, padding);
        var host = new Border
        {
            Child = surface,
            Margin = kind == SpotlightSurfaceKind.Row ? new Thickness(0, 0, 0, 3) : new Thickness(0, 0, 0, 12),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
        };
        return host;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        targetPoint = e.GetPosition(this);
        targetPresence = 1;
        Wake();
    }

    private void Wake()
    {
        if (reduceMotion)
        {
            presence = pointerInside ? 1 : 0;
            ApplyLight();
            return;
        }
        if (animating) return;
        animating = true;
        CompositionTarget.Rendering += OnFrame;
    }

    private void Stop()
    {
        if (!animating) return;
        animating = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var follow = pointerInside ? 0.35 : 0.22;
        smoothPoint = new Point(
            smoothPoint.X + (targetPoint.X - smoothPoint.X) * follow,
            smoothPoint.Y + (targetPoint.Y - smoothPoint.Y) * follow);
        var goal = pointerInside ? targetPresence : 0;
        presence += (goal - presence) * (pointerInside ? 0.18 : 0.12);
        if (!pointerInside && presence < 0.02) presence = 0;
        ApplyLight();
        var settled = !pointerInside && presence <= 0.001;
        if (settled || reduceMotion) Stop();
    }

    private void ApplyLight()
    {
        var size = SpotlightTokens.Dark.SpotlightSize;
        lightBrush.Center = smoothPoint;
        lightBrush.GradientOrigin = smoothPoint;
        lightBrush.RadiusX = size;
        lightBrush.RadiusY = size;
        light.Opacity = presence;
    }
}