using Godot;

public partial class SaveManager : Node
{
    public static SaveManager Instance { get; private set; }

    public override void _EnterTree()
    {
        Instance = this;
    }

    private SaveData CollectSaveData()
    {
        SaveData data = new SaveData();

        data.Currency = GameStatsManager.Instance.Currency;
        data.TotalCatches = GameStatsManager.Instance.TotalCatches;

        data.RodStrength = UpgradesManager.Instance.GetLevel(UpgradeType.RodStrength);
        data.HookStrength = UpgradesManager.Instance.GetLevel(UpgradeType.HookStrength);
        data.ShopQuality = UpgradesManager.Instance.GetLevel(UpgradeType.ShopQuality);

        for (int i = 1; i <= 4; i++)
        {
            data.UnlockedLevels[i] = LevelManager.Instance.IsLevelUnlocked(i);
        }

        return data;
    }
}