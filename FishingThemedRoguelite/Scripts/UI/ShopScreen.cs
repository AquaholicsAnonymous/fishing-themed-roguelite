using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class ShopScreen : CanvasLayer
{
    [Export]
    public BaseButton BackButton { get; private set; }

    [Export]
    private BaseButton _sellButton;

    [Export]
    private Label _pricePerCatchLabel;

    [Export]
    private Label _totalSalePriceLabel;

    private int PricePerCatch => UpgradesManager.Instance.GetLevel(UpgradeType.ShopQuality);
    private int TotalSalePrice
    {
        get
        {
            int totalCatches = GameStatsManager.Instance.TotalCatches;
            int level = UpgradesManager.Instance.GetLevel(UpgradeType.ShopQuality);
            return totalCatches * level;
        }
    }

    public override void _Ready()
    {
        AddToGroup("closable_menus");

        if (BackButton != null)
        {
            BackButton.Pressed += CloseMenu;
        }

        if (_sellButton != null)
        {
            _sellButton.Pressed += SellCatches;
        }

        RefreshUI();

        VisibilityChanged += () =>
        {
            if (Visible)
            {
                RefreshUI();
            }
        };
    }

    private void SellCatches()
    {
        int amount = TotalSalePrice;

        if (GameStatsManager.Instance.TrySellCatch(GameStatsManager.Instance.TotalCatches))
        {
            GameStatsManager.Instance.AddCurrency(amount);
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        UpdateButtonStates();
        UpdateLabelStates();
    }

    private void UpdateButtonStates()
    {
        _sellButton.Disabled = GameStatsManager.Instance.TotalCatches <= 0;
    }

    private void UpdateLabelStates()
    {
        _pricePerCatchLabel.Text = $"${PricePerCatch}/catch";
        _totalSalePriceLabel.Text = $"total sale price: {TotalSalePrice}";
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
