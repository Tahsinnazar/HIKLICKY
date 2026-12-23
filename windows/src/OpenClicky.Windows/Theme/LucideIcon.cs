// Lucide 0.539.0 outline icons, ISC. Bundled SVGs live in Assets/Lucide.

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace HiKlickey.Windows.Theme;

internal static class LucideIcon
{
    public const double DefaultSize = 17;
    public const double StrokeWidth = 1.7;

    private static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase)
    {
        ["up"] = "chevron-up",
        ["down"] = "chevron-down",
        ["back"] = "chevron-left",
        ["next"] = "chevron-right",
        ["plus"] = "plus",
        ["mic"] = "mic",
        ["chat"] = "message-square",
        ["screen"] = "monitor",
        ["stack"] = "layers",
        ["gear"] = "settings",
        ["search"] = "search",
        ["grid"] = "layout-grid",
        ["shield"] = "shield",
        ["pen"] = "pencil",
        ["pointer"] = "mouse-pointer-2",
        ["clock"] = "clock",
        ["head"] = "headphones",
        ["menu"] = "menu",
        ["key"] = "key-round",
        ["copy"] = "copy",
        ["refresh"] = "refresh-cw",
        ["moon"] = "moon",
        ["send"] = "arrow-up",
        ["home"] = "house",
        ["play"] = "play",
        ["pause"] = "pause",
        ["check"] = "check",
        ["close"] = "x",
        ["calendar"] = "calendar",
        ["more"] = "ellipsis",
        ["mute"] = "mic-off",
        ["stop"] = "square",
        ["attach"] = "paperclip",
        ["delete"] = "trash-2",
        ["bot"] = "bot",
        ["tasks"] = "list-checks",
        ["plugins"] = "blocks",
        ["previous"] = "skip-back",
        ["skip"] = "skip-forward",
        ["reset"] = "rotate-ccw",
        ["hide"] = "eye-off",
        ["show"] = "eye",
        ["marker"] = "highlighter",
        ["power"] = "power",
        ["info"] = "info",
        ["globe"] = "globe",
        ["keyboard"] = "keyboard",
        ["music"] = "music",
        ["sparkle"] = "sparkles",
        ["mail"] = "mail",
        ["sun"] = "sun",
        ["moon"] = "moon",
        ["auto"] = "sun-moon",
        ["wave"] = "sparkles",
        ["waveform"] = "audio-waveform",
        ["completed"] = "circle-check",
        ["teacher"] = "graduation-cap",
        ["clipboard"] = "clipboard",
        ["activity"] = "activity",
        ["notes"] = "pencil",
        ["shelf"] = "layers",
        ["timer"] = "clock",
        ["home"] = "house",
        ["transcript"] = "message-square",
        ["agent"] = "bot",
        ["workspace"] = "bot",
        ["settings"] = "settings",
        ["shortcuts"] = "keyboard",
        ["system"] = "activity",
        ["agents"] = "bot",
        ["media"] = "music",
    };

    public static string ForTourSymbol(string? symbol) => symbol switch
    {
        "hand.wave.fill" => "wave",
        "waveform" => "mic",
        "envelope.fill" => "mail",
        "sparkles" => "sparkle",
        "eye.fill" => "show",
        "checkmark.circle.fill" => "completed",
        "power" => "power",
        _ => "sparkle",
    };

    public static string ForComponent(string id) => Files.ContainsKey(id) ? id : "grid";

    public static FrameworkElement Create(string key, double size = DefaultSize, Brush? stroke = null)
    {
        var canvas = new Canvas { Width = 24, Height = 24, IsHitTestVisible = false };
        foreach (var shape in Shapes(key, stroke ?? Brushes.White))
        {
            canvas.Children.Add(shape);
        }
        return new Viewbox
        {
            Width = size,
            Height = size,
            Child = canvas,
            Stretch = Stretch.Uniform,
            IsHitTestVisible = false,
        };
    }

    public static bool Has(string key) => Files.ContainsKey(key) || File.Exists(AssetPath(key));

    private static IEnumerable<Shape> Shapes(string key, Brush stroke)
    {
        var path = AssetPath(Files.TryGetValue(key, out var file) ? file : key);
        if (!File.Exists(path))
        {
            System.Diagnostics.Debug.WriteLine($"Lucide mapping missing: {key}");
            yield break;
        }
        var document = XDocument.Load(path);
        XNamespace ns = "http://www.w3.org/2000/svg";
        foreach (var element in document.Root!.Elements())
        {
            var shape = ShapeFor(element, ns, stroke);
            if (shape is not null) yield return shape;
        }
    }

    private static Shape? ShapeFor(XElement element, XNamespace ns, Brush stroke)
    {
        Shape? shape = element.Name.LocalName switch
        {
            "path" => new System.Windows.Shapes.Path { Data = Geometry.Parse(element.Attribute("d")?.Value ?? "") },
            "circle" => new Ellipse
            {
                Width = Num(element, "r") * 2,
                Height = Num(element, "r") * 2,
            },
            "rect" => new Rectangle
            {
                Width = Num(element, "width"),
                Height = Num(element, "height"),
                RadiusX = Num(element, "rx"),
                RadiusY = Num(element, "ry", Num(element, "rx")),
            },
            "line" => new Line
            {
                X1 = Num(element, "x1"),
                Y1 = Num(element, "y1"),
                X2 = Num(element, "x2"),
                Y2 = Num(element, "y2"),
            },
            "polyline" or "polygon" => new Polyline { Points = PointCollection.Parse((element.Attribute("points")?.Value ?? "").Replace(',', ' ')) },
            _ => null,
        };
        if (shape is null) return null;
        if (shape is Ellipse ellipse)
        {
            Canvas.SetLeft(ellipse, Num(element, "cx") - ellipse.Width / 2);
            Canvas.SetTop(ellipse, Num(element, "cy") - ellipse.Height / 2);
        }
        if (shape is Rectangle rectangle)
        {
            Canvas.SetLeft(rectangle, Num(element, "x"));
            Canvas.SetTop(rectangle, Num(element, "y"));
        }
        shape.Stroke = stroke;
        shape.StrokeThickness = StrokeWidth;
        shape.StrokeStartLineCap = PenLineCap.Round;
        shape.StrokeEndLineCap = PenLineCap.Round;
        shape.StrokeLineJoin = PenLineJoin.Round;
        shape.Fill = Brushes.Transparent;
        shape.SnapsToDevicePixels = true;
        return shape;
    }

    private static double Num(XElement element, string name, double fallback = 0) =>
        double.TryParse(element.Attribute(name)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static string AssetPath(string file) =>
        System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Lucide", file.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ? file : file + ".svg");
}
