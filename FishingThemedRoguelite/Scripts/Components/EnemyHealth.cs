using Godot;

namespace FishingThemedRoguelite.Components;

public partial class EnemyHealth : Node
{
    [Signal]
    public delegate void HealthChangedEventHandler(
        int currentHealth, int maxHealth);

    [Signal]
    public delegate void DiedEventHandler();

    [Export] public int MaxHealth = 3;

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvulnerable { get; set; }

    public override void _Ready()
    {
        MaxHealth = Mathf.Max(1, MaxHealth);
        CurrentHealth = MaxHealth;

        EmitSignal(
            SignalName.HealthChanged,
            CurrentHealth,
            MaxHealth
        );
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || IsInvulnerable || amount <= 0)
        {
            return;
        }

        CurrentHealth = HealthComponent.CalculateRemainingHealth(
            CurrentHealth,
            amount
        );

        GD.Print($"{GetParent().Name}: {CurrentHealth}/{MaxHealth} HP");

        EmitSignal(
            SignalName.HealthChanged,
            CurrentHealth,
            MaxHealth
        );

        if (CurrentHealth == 0)
        {
            IsDead = true;

            GetParent().ProcessMode = ProcessModeEnum.Disabled;

            EmitSignal(SignalName.Died);
            GetParent().QueueFree();
        }
    }
}
