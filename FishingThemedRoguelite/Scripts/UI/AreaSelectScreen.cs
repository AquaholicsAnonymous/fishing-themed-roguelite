using FishingThemedRoguelite.Exceptions;
using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class AreaSelectScreen : CanvasLayer
{
    [Signal]
    public delegate void MenuClosedEventHandler();

    [Export]
    private Container ButtonContainer { get; set; }

    [Export]
    private BaseButton BackButton { get; set; }

    [Export]
    private Godot.Collections.Array<PackedScene> LevelScenes { get; set; } = new();

    public override void _Ready()
    {
        AddToGroup("closable_menus");

        if (BackButton != null)
        {
            BackButton.Pressed += CloseMenu;
        }

        for (int i = 0; i < ButtonContainer.GetChildCount(); i++)
        {
            if (ButtonContainer.GetChild(i) is TextureButton button)
            {
                int levelIndex = i;
                int levelNum = i + 1;

                button.Disabled = !LevelManager.Instance.IsLevelUnlocked(levelNum);
                button.Pressed += () => OnLevelSelected(levelIndex);
            }
        }
    }

    private void OnLevelSelected(int levelIndex)
    {
        if (levelIndex >= 0 && levelIndex < LevelScenes.Count && LevelScenes[levelIndex] != null)
        {
            _ = SceneManager.Instance.ChangeToScene(
                LevelScenes[levelIndex].ResourcePath,
                ScreenOverlayManager.Instance.FadeIn()
                );
        }
        else
        {
            throw new ExpectedNodeException($"Level scene at index {levelIndex} is missing or unassigned on {Name}.");
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (Visible && !GetTree().Paused && @event.IsActionPressed("ui_cancel"))
        {
            CloseMenu();
            GetViewport().SetInputAsHandled();
        }
    }

    public void CloseMenu()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
    }
}
