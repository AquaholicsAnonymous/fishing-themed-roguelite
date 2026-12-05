using Godot;
using System;

namespace FishingThemedRoguelite.Autoloads;

public partial class PauseManager : Node
{
    public static PauseManager Instance { get; private set; }

    public event Action<bool> PauseStateChanged;

    public bool CanPause { get; set; } = true;
    public bool IsPaused => GetTree().Paused;

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("pause") && CanPause)
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
        }
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool pause)
    {
        if (pause && !CanPause)
        {
            return;
        }

        GetTree().Paused = pause;
        PauseStateChanged?.Invoke(pause);
    }
}
