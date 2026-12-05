using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class MainMenu : Control
{
    [Export]
    private PackedScene _hubScene;

    public override void _Ready()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = false;
        }
    }

    public override void _ExitTree()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = true;
        }
    }

    private void OnPlayButtonPressed()
    {
        GetTree().ChangeSceneToPacked(_hubScene);
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
