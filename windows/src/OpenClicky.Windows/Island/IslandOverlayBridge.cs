namespace HiKlickey.Windows.Island;

/// <summary>Runtime host for cards that used to open their own top-level windows.</summary>
internal static class IslandOverlayBridge
{
    public static IslandWindowManager? Manager { get; set; }
}
