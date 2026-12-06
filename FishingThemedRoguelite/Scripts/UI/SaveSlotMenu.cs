using Godot;
using System;
using FishingThemedRoguelite.Autoloads;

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
		if (SaveManager.Instance.LoadSlot(slot))
		{
			SlotLoaded?.Invoke();
		}
	}

	private void OnBackButtonPressed()
	{
		BackRequested?.Invoke();
	}
}
