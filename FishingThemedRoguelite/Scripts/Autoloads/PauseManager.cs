using Godot;
using System;

namespace FishingThemedRoguelite.Autoloads;

public partial class PauseManager : Node
{
    public static PauseManager Instance { get; private set; }

    public event Action<bool> PauseStateChanged;

    public bool CanPause { get; set; } = true;
    
    public bool IsPaused
    {
        get => GetTree().Paused;
        set => SetPaused(value);
    }

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    private void SetPaused(bool pause)
    {
        if (pause && !CanPause)
        {
            return;
        }

        GetTree().Paused = pause;
        PauseStateChanged?.Invoke(pause);
    }
}
