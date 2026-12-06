using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class MainMenu : Control
{
    private MarginContainer _mainMenuContainer;
    private SaveSlotMenu _saveSlotMenu;

    public override void _Ready()
    {
        _mainMenuContainer = GetNode<MarginContainer>("MarginContainer");
        _saveSlotMenu = GetNode<SaveSlotMenu>("SaveSlotMenu");

        _saveSlotMenu.SlotLoaded += OnSlotLoaded;
        _saveSlotMenu.BackRequested += OnBackRequested;
    }

    private void OnPlayButtonPressed()
    {
        _mainMenuContainer.Hide();
        _saveSlotMenu.Show();
    }

    private void OnSlotLoaded()
    {
        GetTree().ChangeSceneToFile("uid://d04iphpirleet");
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