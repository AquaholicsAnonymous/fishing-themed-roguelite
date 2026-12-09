using Godot;
using System.Text.Json;
using FishingThemedRoguelite.Systems;
using System;
using System.IO;

namespace FishingThemedRoguelite.Autoloads;

public partial class SaveManager : Node
{
    public static SaveManager Instance { get; private set; }

    public int CurrentSlot { get; private set; } = 1;

    private bool _hasLoadedGame = false;

    public override void _EnterTree()
    {
        Instance = this;
    }

    private string GetSavePath(int slot)
    {
        return $"user://save{slot}.json";
    }

    public void LoadSlot(int slot)
    {
        if (slot < 1 || slot > 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot), slot, "Slot must be between 1 and 3.");
        }

        CurrentSlot = slot;
        _hasLoadedGame = false;

        ApplySaveData(LoadGame());
    }

    public bool HasSaveData(int slot)
    {
        if (slot < 1 || slot > 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot), slot, "Slot must be between 1 and 3.");
        }

        return Godot.FileAccess.FileExists(GetSavePath(slot));
    }

    public void DeleteSlot(int slot)
    {
        if (slot < 1 || slot > 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot), slot, "Slot must be between 1 and 3.");
        }

        string path = GetSavePath(slot);

        if (!Godot.FileAccess.FileExists(path))
        {
            return;
        }

        Error error = DirAccess.RemoveAbsolute(path);

        if (error != Error.Ok)
        {
            throw new IOException(
                $"Failed to delete save file '{path}': {error}");
        }
    }    

    public void AutoSave()
    {
        if (!_hasLoadedGame)
        {
            throw new InvalidOperationException(
                "A game must be loaded before saving.");
        }

        SaveGame();
        _hasLoadedGame = false;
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

    private void SaveGame()
    {
        SaveData data = CollectSaveData();

        JsonSerializerOptions options = new()
        {
            WriteIndented = true
        };

        string json = JsonSerializer.Serialize(data, options);

        string path = GetSavePath(CurrentSlot);

        using var file = Godot.FileAccess.Open(
            path,
            Godot.FileAccess.ModeFlags.Write
        );

        if (file == null)
        {
            throw new IOException(
                $"Failed to open save file '{path}': {Godot.FileAccess.GetOpenError()}");
        }

        if (!file.StoreString(json))
        {
            throw new IOException(
                $"Failed to write save file '{path}': {file.GetError()}");
        }

        GD.Print("Game saved successfully!");
    }

    private SaveData LoadGame()
    {
        string path = GetSavePath(CurrentSlot);

        if (!Godot.FileAccess.FileExists(path))
        {
            GD.Print("No save file found.");
            return new SaveData();
        }

        using var file = Godot.FileAccess.Open(
            path,
            Godot.FileAccess.ModeFlags.Read
        );

        if (file == null)
        {
            GD.PrintErr("Failed to open save file.");
            return null;
        }

        string json = file.GetAsText();

        return JsonSerializer.Deserialize<SaveData>(json)
            ?? throw new JsonException($"Save file '{path}' contains null.");
    }

    private void ApplySaveData(SaveData data)
    {
        GameStatsManager.Instance.RestoreStats(
            data.Currency,
            data.TotalCatches
        );

        UpgradesManager.Instance.RestoreUpgrades(
            data.RodStrength,
            data.HookStrength,
            data.ShopQuality
        );

        LevelManager.Instance.RestoreLevels(
            data.UnlockedLevels
        );

        _hasLoadedGame = true;
    }
}
