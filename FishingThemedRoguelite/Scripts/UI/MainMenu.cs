using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class MainMenu : Control
{
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScreenPath { get; set; }

    private void OnPlayButtonPressed()
    {
        _ = SceneManager.Instance.ChangeToScene(GameScreenPath, ScreenOverlayManager.Instance.FadeIn());
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
