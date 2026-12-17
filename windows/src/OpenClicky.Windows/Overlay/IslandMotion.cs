//
//  IslandMotion.cs
//  OpenClicky
//
//  Timings for the island opening into a transcript. Windows' "Animation effects" switch
//  (SystemParameters.ClientAreaAnimation) turns travel and scale into an immediate change.
//  Labels stay either way.
//

using System.Windows;

namespace OpenClicky.Windows.Overlay;

public static class IslandMotion
{
    /// <summary>The pill growing into the listening strip.</summary>
    public const double ExpandSeconds = 0.18;

    /// <summary>A status crossfade. Text itself is not animated character by character.</summary>
    public const double StatusSeconds = 0.12;

    /// <summary>True when Windows asks for reduced motion, or a test forces it.</summary>
    public static bool Reduced { get; set; }

    public static double Seconds(double durationSeconds) => Reduced ? 0 : durationSeconds;

    /// <summary>Reads the system animation switch. Call once on the UI thread at startup.</summary>
    public static void ApplySystemPreference() => Reduced = !SystemParameters.ClientAreaAnimation;
}
