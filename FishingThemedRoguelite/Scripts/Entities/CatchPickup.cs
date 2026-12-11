using FishingThemedRoguelite.Autoloads;
using Godot;

namespace FishingThemedRoguelite.Entities;

public partial class CatchPickup : Area2D
{
    [Export] public Texture2D PickupTexture { get; set; }
    [Export] public float DisplaySize = 28f;

    private float _pickupDelay = 0.15f;
    private bool _collected;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = 1;
        Monitoring = true;
        Monitorable = false;
        ZIndex = 10;

        PickupTexture ??= GD.Load<Texture2D>(
            "res://assets/sprites/hud_gem_blue.png"
        );

        if (PickupTexture == null)
        {
            GD.PushError("CatchPickup: the pickup texture could not be loaded.");
            QueueFree();
            return;
        }

        float longestSide = Mathf.Max(
            PickupTexture.GetWidth(),
            PickupTexture.GetHeight()
        );

        float spriteScale = Mathf.Max(1f, DisplaySize) /
            Mathf.Max(1f, longestSide);

        AddChild(new Sprite2D
        {
            Name = "Visual",
            Texture = PickupTexture,
            Scale = Vector2.One * spriteScale
        });

        AddChild(new CollisionShape2D
        {
            Shape = new CircleShape2D
            {
                Radius = 18f
            }
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_collected)
        {
            return;
        }

        _pickupDelay -= (float)delta;

        if (_pickupDelay > 0f)
        {
            return;
        }

        foreach (Node2D body in GetOverlappingBodies())
        {
            if (body is Player player && player.IsPlayerMovable)
            {
                Collect();
                break;
            }
        }
    }

    private void Collect()
    {
        if (_collected ||
            !GodotObject.IsInstanceValid(GameStatsManager.Instance))
        {
            return;
        }

        _collected = true;
        GameStatsManager.Instance.RegisterCatch();
        QueueFree();
    }
}
