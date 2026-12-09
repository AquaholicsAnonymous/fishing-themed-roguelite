using Godot;
using System;
using FishingThemedRoguelite.Autoloads;
using System.IO;
using System.Text.Json;

namespace FishingThemedRoguelite.UI;

public partial class SaveSlotMenu : Control
{
    public event Action SlotLoaded;
    public event Action BackRequested;

    public override void _Ready()
    {
        var container = GetNode<VBoxContainer>(
            "CenterContainer/VBoxContainer"
        );

        container.GetNode<Button>("Slot1Button").Pressed
            += () => OnSlotPressed(1);

        container.GetNode<Button>("Slot2Button").Pressed
            += () => OnSlotPressed(2);

        container.GetNode<Button>("Slot3Button").Pressed
            += () => OnSlotPressed(3);

        container.GetNode<Button>("BackButton").Pressed
            += OnBackButtonPressed;

        Hide();
    }

    private void OnSlotPressed(int slot)
    {
        try
        {
            SaveManager.Instance.LoadSlot(slot);
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            GD.PushError($"Could not load slot {slot}: {ex}");
            return;
        }

        SlotLoaded?.Invoke();
    }

    private void OnBackButtonPressed()
    {
        BackRequested?.Invoke();
    }
}
