using System.Collections.Generic;
namespace FishingThemedRoguelite.Systems;

public class SaveData
{
    public int Currency { get; set; } = 100;
    public int TotalCatches { get; set; } = 0;

    public int RodStrength { get; set; } = 1;
    public int HookStrength { get; set; } = 1;
    public int ShopQuality { get; set; } = 1;

    public Dictionary<int, bool> UnlockedLevels { get; set; }
        = new()
        {
            {1, true},
            {2, false},
            {3, false},
            {4, false}
        };
}
