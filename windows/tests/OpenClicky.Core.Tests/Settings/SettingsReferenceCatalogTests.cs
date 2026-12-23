using HiKlickey.Core.Settings;

namespace HiKlickey.Core.Tests.Settings;

public sealed class SettingsReferenceCatalogTests
{
    [Fact]
    public void ListsTheThirtyThreeReferenceCategoriesOnce()
    {
        Assert.Equal(33, SettingsReferenceCatalog.All.Count);
        Assert.Equal(33, SettingsReferenceCatalog.All.Select(entry => entry.Name).Distinct().Count());
        Assert.Contains(SettingsReferenceCatalog.All, entry => entry.Name == "Diagnostics");
        Assert.All(SettingsReferenceCatalog.All, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Destination.Title)));
    }
}
