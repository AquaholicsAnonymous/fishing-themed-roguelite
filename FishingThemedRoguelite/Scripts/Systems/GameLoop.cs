using FishingThemedRoguelite.Components;
using FishingThemedRoguelite.UI;
using FishingThemedRoguelite.Entities;
using Godot;
using FishingThemedRoguelite.Autoloads;

namespace FishingThemedRoguelite.Systems;

public partial class GameLoop : Node2D
{
    private const int StartingHealth = 6;
    private const double DamageCooldown = 1.0;

    private HealthComponent _health;
    private HeartBar _heartBar;
    private Player _player;
    private DeathScreen _deathScreen;

    private double _damageCooldownRemaining;
    private bool _isReturningToHub;

    public override void _Ready()
    {
        _health = GetNode<HealthComponent>("HealthComponent");
        _heartBar = GetNode<HeartBar>("HUD/MarginContainer/HBoxContainer/HeartBar");
        _player = GetNode<Player>("Player");

        _deathScreen = GetNode<DeathScreen>("DeathScreen");
        _deathScreen.Hide();

        _health.OnHealthChanged += OnHealthChanged;

        _health.CurrentHealth = StartingHealth;

        GameStatsManager.Instance.InitialCatches = GameStatsManager.Instance.TotalCatches;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_damageCooldownRemaining > 0)
        {
            _damageCooldownRemaining -= delta;
        }
    }

    public void TakeDamage(int amount)
    {
        if (_isReturningToHub ||
            _player.IsInvulnerable ||
            _damageCooldownRemaining > 0 ||
            amount <= 0)
        {
            return;
        }

        _damageCooldownRemaining = DamageCooldown;
        _health.CurrentHealth = HealthComponent.CalculateRemainingHealth(
            _health.CurrentHealth, amount);
    }

    private void OnHealthChanged(int newHealth, int oldHealth)
    {
        _heartBar.UpdateHealth(newHealth);

        GD.Print($"Health: {oldHealth} -> {newHealth}");

        if (newHealth <= 0 && !_isReturningToHub)
        {
            _isReturningToHub = true;
            _player.IsPlayerMovable = false;
            
            int catchesGained = GameStatsManager.Instance.CatchesGained;
            int catchesLost = (int)(catchesGained * 0.3);
            GameStatsManager.Instance.SubtractCatches(catchesLost);

            Callable.From(ShowDeathScreen).CallDeferred();
        }
    }

    private void ShowDeathScreen()
    {
        GetTree().Paused = true;

        _deathScreen.Show();
    }

    public void WinGame()
    {
        if (_isReturningToHub)
        {
            return;
        }

        _isReturningToHub = true;
        _player.IsPlayerMovable = false;

        Callable.From(ShowWinScreen).CallDeferred();
    }

    private void ShowWinScreen()
    {
        WinScreen winScreen = GetNode<WinScreen>("WinScreen");

        GetTree().Paused = true;

        winScreen.DisplayCatchesGained();
        winScreen.Show();
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_health))
        {
            _health.OnHealthChanged -= OnHealthChanged;
        }
    }
}
