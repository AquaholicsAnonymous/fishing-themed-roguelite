using Godot;
using System;

public partial class MainMenu : Control
{
    private void OnPlayButtonPressed()
    {
        GetTree().ChangeSceneToFile("uid://d04iphpirleet");
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
