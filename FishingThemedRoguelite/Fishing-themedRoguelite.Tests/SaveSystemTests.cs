using System.Text.Json;
using FishingThemedRoguelite.Systems;
using Xunit;

namespace Fishing_themedRoguelite.Tests;

public class SaveSystemTests
{
    [Fact]
    public void NewSaveData_HasDefaultValues()
    {
        var data = new SaveData();

        Assert.Equal(100, data.Currency);
        Assert.Equal(0, data.TotalCatches);
        Assert.Equal(1, data.RodStrength);
        Assert.Equal(1, data.HookStrength);
        Assert.Equal(1, data.ShopQuality);
    }

    [Fact]
    public void NewSaveData_OnlyFirstLevelIsUnlocked()
    {
        var data = new SaveData();

        Assert.True(data.UnlockedLevels[1]);
        Assert.False(data.UnlockedLevels[2]);
        Assert.False(data.UnlockedLevels[3]);
        Assert.False(data.UnlockedLevels[4]);
    }

    [Fact]
    public void SaveData_JsonRoundTrip_PreservesValues()
    {
        var original = new SaveData
        {
            Currency = 350,
            TotalCatches = 15,
            RodStrength = 3,
            HookStrength = 2,
            ShopQuality = 4
        };

        original.UnlockedLevels[2] = true;

        string json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<SaveData>(json);

        Assert.NotNull(restored);
        Assert.Equal(original.Currency, restored.Currency);
        Assert.Equal(original.TotalCatches, restored.TotalCatches);
        Assert.Equal(original.RodStrength, restored.RodStrength);
        Assert.Equal(original.HookStrength, restored.HookStrength);
        Assert.Equal(original.ShopQuality, restored.ShopQuality);
        Assert.True(restored.UnlockedLevels[2]);
        Assert.False(restored.UnlockedLevels[3]);
    }
}
