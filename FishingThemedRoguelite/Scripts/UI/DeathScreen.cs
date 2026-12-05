using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class DeathScreen : CanvasLayer
{
	private void OnContinueButtonPressed()
    {
        GetTree().Paused = false;

		GetTree().ChangeSceneToFile("uid://d04iphpirleet");
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Paused = false;

		GetTree().ChangeSceneToFile("uid://lal7mifx14re");
    }
}
