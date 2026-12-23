// The original settings pages, kept alive while the island is collapsed so reopening restores the page.

using HiKlickey.Core.Settings;
using HiKlickey.Windows.AppWindow;

namespace HiKlickey.Windows.Island;

internal sealed class IslandSettingsHost
{
    private SettingsSurface? surface;

    public SettingsSurface Open(MainWindowServices services, DictationSection? section, DictationSettingsPage? settingsPage)
    {
        if (surface is null && section is null && settingsPage is null) settingsPage = DictationSettingsPage.General;
        surface ??= new SettingsSurface(services);
        surface.Open(section, settingsPage);
        return surface;
    }

    public void StopTour() => surface?.Tour.Stop();

    public static bool GoBack(SettingsSurface surface)
    {
        if (surface.TopSheet is { } sheet) sheet.Close();
        else if (surface.Tour.IsRunning) surface.Tour.Stop();
        else if (surface.Model.IsSearching) surface.Model.SearchText = "";
        else if (surface.Model.CanGoBack) surface.Model.GoBack();
        else return false;
        return true;
    }
}
