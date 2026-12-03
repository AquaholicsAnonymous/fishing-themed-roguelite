using Godot;
using System;

namespace FishingThemedRoguelite.UI;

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
