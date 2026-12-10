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

    private VBoxContainer _slotSelection;
    private VBoxContainer _slotOptions;
    private Label _slotTitle;
    private Button _continueButton;
    private Button _deleteButton;
    private ConfirmationDialog _deleteConfirmation;

    private int _selectedSlot;

    public override void _Ready()
    {
        _slotSelection = GetNode<VBoxContainer>(
            "CenterContainer/VBoxContainer"
        );

        _slotOptions = GetNode<VBoxContainer>(
            "CenterContainer/SlotOptions"
        );

        _slotTitle = _slotOptions.GetNode<Label>("Title");
        _continueButton = _slotOptions.GetNode<Button>("ContinueButton");
        _deleteButton = _slotOptions.GetNode<Button>("DeleteButton");

        _deleteConfirmation = GetNode<ConfirmationDialog>("DeleteConfirmation");

        _slotSelection.GetNode<Button>("Slot1Button").Pressed
            += () => OnSlotPressed(1);

        _slotSelection.GetNode<Button>("Slot2Button").Pressed
            += () => OnSlotPressed(2);

        _slotSelection.GetNode<Button>("Slot3Button").Pressed
            += () => OnSlotPressed(3);

        _slotSelection.GetNode<Button>("BackButton").Pressed
            += OnBackButtonPressed;

        _continueButton.Pressed += OnContinuePressed;
        _deleteButton.Pressed += OnDeletePressed;

        _slotOptions.GetNode<Button>("BackButton").Pressed
            += ShowSlotSelection;

        _deleteConfirmation.Confirmed += OnDeleteConfirmed;
        _deleteConfirmation.OkButtonText = "Delete";
        _deleteConfirmation.Title = "Delete Save Data";

        ShowSlotSelection();
        Hide();
    }

    private void OnSlotPressed(int slot)
    {
        _selectedSlot = slot;

        bool hasSaveData = SaveManager.Instance.HasSaveData(slot);

        _slotTitle.Text = $"Slot {slot}";
        _continueButton.Text = hasSaveData ? "Continue" : "New Game";
        _deleteButton.Disabled = !hasSaveData;

        _slotSelection.Hide();
        _slotOptions.Show();
    }

    private void OnContinuePressed()
    {
        try
        {
            SaveManager.Instance.LoadSlot(_selectedSlot);
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            GD.PushError($"Could not load slot {_selectedSlot}: {ex}");
            return;
        }

        SlotLoaded?.Invoke();
    }

    private void OnDeletePressed()
    {
        _deleteConfirmation.DialogText =
            $"Are you sure you want to delete Slot {_selectedSlot}?\n" +
            "This action cannot be undone.";

        _deleteConfirmation.PopupCentered();
    }

    private void OnDeleteConfirmed()
    {
        try
        {
            SaveManager.Instance.DeleteSlot(_selectedSlot);
        }
        catch (IOException ex)
        {
            GD.PushError($"Could not delete slot {_selectedSlot}: {ex}");
            return;
        }

        ShowSlotSelection();
    }

    private void ShowSlotSelection()
    {
        _slotOptions.Hide();
        _slotSelection.Show();
    }

    private void OnBackButtonPressed()
    {
        BackRequested?.Invoke();
    }
}
