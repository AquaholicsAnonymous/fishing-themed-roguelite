using Godot;
using System.Text.Json;
using FishingThemedRoguelite.Systems;

namespace FishingThemedRoguelite.Autoloads;

public partial class SaveManager : Node
{
	public static SaveManager Instance { get; private set; }

	public int CurrentSlot { get; private set; } = 1;

	public override void _EnterTree()
	{
		Instance = this;
	}

	private string GetSavePath()
	{
		return $"user://save{CurrentSlot}.json";
	}

	public void SelectSlot(int slot)
	{
		if (slot < 1 || slot > 3)
		{
			return;
		}

		if (CurrentSlot != slot)
		{
			_hasLoadedGame = false;
		}

		CurrentSlot = slot;
	}

	public bool LoadSlot(int slot)
	{
		if (slot < 1 || slot > 3)
		{
			return false;
		}

		SelectSlot(slot);

		SaveData data = LoadGame();

		if (data == null)
		{
			return false;
		}

		ApplySaveData(data);

		return true;
	}
	
	private bool _hasLoadedGame = false;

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
	public void SaveGame()
	{
		SaveData data = CollectSaveData();

		JsonSerializerOptions options = new()
		{
			WriteIndented = true
		};

		string json = JsonSerializer.Serialize(data, options);

		using var file = Godot.FileAccess.Open(
			GetSavePath(),
			Godot.FileAccess.ModeFlags.Write
		);

		if (file == null)
		{
			GD.PrintErr("Failed to open save file.");
			return;
		}

		file.StoreString(json);

		GD.Print("Game saved successfully!");
	}

	private SaveData LoadGame()
	{
		string path = GetSavePath();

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

		SaveData data = JsonSerializer.Deserialize<SaveData>(json);

		return data;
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

	public void AutoSave()
	{
		if (!_hasLoadedGame)
		{
			return;
		}

		SaveGame();
		_hasLoadedGame = false;
	}
}
