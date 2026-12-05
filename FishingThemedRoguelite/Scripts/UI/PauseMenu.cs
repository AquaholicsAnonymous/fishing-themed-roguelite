using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class PauseMenu : CanvasLayer
{
    public static PauseMenu Instance { get; private set; }

    public bool CanPause { get; set; } = true;

    public override void _Ready()
    {
        Instance = this;

        Hide();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            if (!CanPause || GetTree().GetFirstNodeInGroup("disable_pause") != null)
            {
                return;
            }

            TogglePause();
            GetViewport().SetInputAsHandled();
        }
    }

    public void TogglePause()
    {
        bool newPauseState = !GetTree().Paused;

        if (newPauseState)
        {
            GetTree().CallGroup("closable_menus", nameof(AreaSelectScreen.CloseMenu));
        }

        GetTree().Paused = newPauseState;
        Visible = newPauseState;
    }

    private void OnResumeButtonPressed()
    {
        TogglePause();
    }

    private void OnQuitToMainMenuButtonPressed()
    {
        TogglePause();
        GetTree().ChangeSceneToFile("uid://lal7mifx14re");
    }

    private void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
