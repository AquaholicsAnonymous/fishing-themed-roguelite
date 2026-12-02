using Godot;
using System;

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
        if (!SceneChanger.Instance.ChangeScene(SceneId.MainMenu))
        {
            SceneChanger.Instance.LogError("Failed to load MainMenu.");
        }
    }

    private void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
