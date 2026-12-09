using Godot;
using FishingThemedRoguelite.Autoloads;

namespace FishingThemedRoguelite.UI;

public partial class MainMenu : Control
{
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScreenPath { get; set; }

    private MarginContainer _mainMenuContainer;
    private SaveSlotMenu _saveSlotMenu;

    public override void _Ready()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = false;
        }

        _mainMenuContainer = GetNode<MarginContainer>("MarginContainer");
        _saveSlotMenu = GetNode<SaveSlotMenu>("SaveSlotMenu");

        _saveSlotMenu.SlotLoaded += OnSlotLoaded;
        _saveSlotMenu.BackRequested += OnBackRequested;
    }

    public override void _ExitTree()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = true;
        }
    }

    private void OnPlayButtonPressed()
    {
        _mainMenuContainer.Hide();
        _saveSlotMenu.Show();
    }

    private void OnSlotLoaded()
    {
        _ = SceneManager.Instance.ChangeToScene(GameScreenPath);
    }

    private void OnBackRequested()
    {
        _saveSlotMenu.Hide();
        _mainMenuContainer.Show();
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
