using Godot;
using System;

public partial class MainMenu : Control
{
    [Export]
    public PackedScene GameplayScene { get; set; }

    [Export]
    public Button PlayButton { get; set; }

    [Export]
    public Button QuitButton { get; set; }
    
    private MainMenuLogic _logic;

    public override void _Ready()
    {
        _logic = new MainMenuLogic(SceneChanger.Instance);

        if (PlayButton != null)
        {
            PlayButton.Pressed += _logic.Play;
        }
        else
        {
            SceneChanger.Instance?.LogError("PlayButton is missing on MainMenu.");
        }

        if (QuitButton != null)
        {
            QuitButton.Pressed += _logic.Quit;
        }
    }

    public override void _ExitTree()
    {
        if (PlayButton != null && _logic != null)
        {
            PlayButton.Pressed -= _logic.Play;
        }

        if (PlayButton != null && _logic != null)
        {
            QuitButton.Pressed -= _logic.Quit;
        }
    }
}
