namespace HiKlickey.Core.Settings;

/// <summary>The 33 HiKlicky.html settings categories, each mapped to an existing destination or search.</summary>
public static class SettingsReferenceCatalog
{
    public sealed record Entry(string Name, DictationDestination Destination, string? Search = null);

    public static IReadOnlyList<Entry> All { get; } =
    [
        new("General", DictationDestination.Of(DictationSettingsPage.General)),
        new("Dictation", DictationDestination.Of(DictationSettingsPage.Dictation)),
        new("Talking", DictationDestination.Of(DictationSettingsPage.Clicky, "Talking")),
        new("How it answers", DictationDestination.Of(DictationSettingsPage.Clicky, "How it answers")),
        new("Hands-free", DictationDestination.Of(DictationSettingsPage.Clicky, "Hands-free")),
        new("Pointer", DictationDestination.Of(DictationSettingsPage.Clicky, "Pointer")),
        new("Drawings", DictationDestination.Of(DictationSettingsPage.Clicky, "Drawings")),
        new("Your models", DictationDestination.Of(DictationSettingsPage.Clicky, "Your models")),
        new("More", DictationDestination.Of(DictationSettingsPage.Clicky, "More")),
        new("Island", DictationDestination.Of(DictationSettingsPage.Island)),
        new("Orb", DictationDestination.Of(DictationSettingsPage.Orb)),
        new("Shortcuts", DictationDestination.Of(DictationSettingsPage.Dictation), "shortcut"),
        new("Audio", DictationDestination.Of(DictationSettingsPage.Dictation), "microphone"),
        new("Words", DictationDestination.Of(DictationSection.Words)),
        new("Writing", DictationDestination.Of(DictationSection.Writing)),
        new("Calendars", DictationDestination.Of(DictationSettingsPage.Calendars)),
        new("Widgets", DictationDestination.Of(DictationSettingsPage.Island), "tiles"),
        new("Models", DictationDestination.Of(DictationSettingsPage.Clicky, "Your models")),
        new("Agents", DictationDestination.Of(DictationSettingsPage.Clicky, "More"), "agent"),
        new("Memory", DictationDestination.Of(DictationSettingsPage.Privacy), "memory"),
        new("Automation", DictationDestination.Of(DictationSettingsPage.Clicky, "More"), "hands-free"),
        new("Plugins", DictationDestination.Of(DictationSettingsPage.Island), "plugins"),
        new("Skills", DictationDestination.Of(DictationSettingsPage.Clicky, "More"), "workspace"),
        new("Integrations", DictationDestination.Of(DictationSettingsPage.Account), "backend"),
        new("Permissions", DictationDestination.Of(DictationSettingsPage.Privacy), "microphone"),
        new("Privacy", DictationDestination.Of(DictationSettingsPage.Privacy)),
        new("Keys & Account", DictationDestination.Of(DictationSettingsPage.Account)),
        new("Account", DictationDestination.Of(DictationSettingsPage.Account)),
        new("Billing", DictationDestination.Of(DictationSettingsPage.Account), "plan"),
        new("Storage", DictationDestination.Of(DictationSettingsPage.Privacy), "where"),
        new("Accessibility", DictationDestination.Of(DictationSettingsPage.General), "reduce motion"),
        new("Updates", DictationDestination.Of(DictationSettingsPage.General), "update"),
        new("Diagnostics", DictationDestination.Of(DictationSettingsPage.General), "bug"),
    ];
}
