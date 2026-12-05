using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class PauseMenu : CanvasLayer
{
    [Export]
    private PackedScene _mainMenu;

    public static PauseMenu Instance { get; private set; }
    public bool CanPause { get; set; } = true;

    public override void _Ready()
    {
        Hide();
        PauseManager.Instance.PauseStateChanged += OnPauseStateChanged;
    }

    public override void _ExitTree()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.PauseStateChanged -= OnPauseStateChanged;
        }
    }

    public void OnPauseStateChanged(bool isPaused)
    {
        Visible = isPaused;
    }

    private void OnResumeButtonPressed()
    {
        PauseManager.Instance.SetPaused(false);
    }

    private void OnQuitToMainMenuButtonPressed()
    {
        PauseManager.Instance.SetPaused(false);
        GetTree().ChangeSceneToPacked(_mainMenu);
    }

    private void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
