using FishingThemedRoguelite.Components;
using Godot;

namespace FishingThemedRoguelite.Entities;

public partial class HookProjectile : CharacterBody2D
{
    [Export] public float TravelSpeed = 650f;
    [Export] public float ReturnSpeed = 900f;
    [Export] public float MaxDistance = 500f;
    [Export] public float MaxLifetime = 8f;

    public bool IsReturning { get; private set; }

    private Player _player;
    private Vector2 _direction;
    private float _distanceTraveled;
    private float _lifetime;
    private int _damage;

    public void Initialize(Player player, Vector2 direction, int damage)
    {
        _player = player;
        _direction = direction.Normalized();
        _damage = Mathf.Max(1, damage);

        AddCollisionExceptionWith(player);
    }

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        ZIndex = 6;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _lifetime += dt;

        if (!GodotObject.IsInstanceValid(_player) ||
            !_player.IsPlayerMovable ||
            _lifetime >= MaxLifetime)
        {
            QueueFree();
            return;
        }

        if (IsReturning)
        {
            ReturnToPlayer(dt);
            return;
        }

        float remaining = Mathf.Max(0f, MaxDistance - _distanceTraveled);
        float distance = Mathf.Min(Mathf.Max(0f, TravelSpeed) * dt, remaining);

        Vector2 previousPosition = GlobalPosition;
        KinematicCollision2D hit = MoveAndCollide(_direction * distance);

        _distanceTraveled += GlobalPosition.DistanceTo(previousPosition);

        if (hit != null)
        {
            if (hit.GetCollider() is Node body)
            {
                EnemyHealth health =
                    body.GetNodeOrNull<EnemyHealth>("EnemyHealth");

                if (health != null)
                {
                    health.TakeDamage(_damage);
                }
            }

            IsReturning = true;
        }
        else if (_distanceTraveled >= MaxDistance || remaining <= 0.01f)
        {
            IsReturning = true;
        }
    }

    private void ReturnToPlayer(float dt)
    {
        Vector2 target = _player.GlobalPosition;
        float step = Mathf.Max(1f, ReturnSpeed) * dt;

        if (GlobalPosition.DistanceTo(target) <= step + 12f)
        {
            QueueFree();
            return;
        }

        // Returning hooks pass through obstacles and do not deal damage.
        GlobalPosition = GlobalPosition.MoveToward(target, step);
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 6f, new Color(0.9f, 0.95f, 1f));

        DrawArc(
            new Vector2(0f, 4f),
            7f,
            0f,
            Mathf.Pi,
            16,
            new Color(0.65f, 0.75f, 0.85f),
            3f,
            true
        );
    }
}
