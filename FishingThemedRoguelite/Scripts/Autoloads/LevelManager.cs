using Godot;
using System;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Autoloads;

public partial class LevelManager : Node
{
    public static LevelManager Instance
    {
        get; private set;
    }

    private Dictionary<int, bool> _unlockedLevels = new()
    {
        {1, true},
        {2, false},
        {3, false},
        {4, false}
    };

    public override void _Ready()
    {
        Instance = this;
    }

    public void UnlockLevel(int levelNum)
    {
        _unlockedLevels[levelNum] = true;
    }

    public bool IsLevelUnlocked(int levelNum)
    {
        return _unlockedLevels.TryGetValue(levelNum, out bool unlocked) && unlocked;
    }

    public void RestoreLevels(Dictionary<int, bool> unlockedLevels)
    {
        for (int i = 1; i <= 4; i++)
        {
            if (unlockedLevels.TryGetValue(i, out bool unlocked))
            {
                _unlockedLevels[i] = unlocked;
            }
            else
            {
                _unlockedLevels[i] = (i == 1);
            }
        }
    }
}
