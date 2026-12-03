using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class PauseMenu : CanvasLayer
{
    public override void _Ready()
    {
        Hide();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (GetTree().CurrentScene?.SceneFilePath.EndsWith("main_menu.tscn") == true)
        {
            return;
        }

        if (@event.IsActionPressed("pause"))
        {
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
