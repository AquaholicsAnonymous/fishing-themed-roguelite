using FishingThemedRoguelite.Autoloads;
using FishingThemedRoguelite.Components;
using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Entities;

public partial class FishingRod : Node2D
{
    [Export] public Player PlayerNode { get; set; }
    [Export] public Node2D ProjectileContainer { get; set; }

    [Export] public int BaseMeleeDamage = 1;
    [Export] public int DamagePerRodLevel = 1;

    [Export] public float RodLength = 110f;
    [Export] public float HitRadius = 12f;
    [Export] public float SwingDuration = 0.22f;
    [Export] public float SwingCooldown = 0.35f;
    [Export] public float SwingArcDegrees = 120f;

    [Export] public int BaseCastDamage = 1;
    [Export] public int DamagePerHookLevel = 1;
    [Export] public float CastCooldown = 0.6f;
    [Export] public PackedScene HookScene;

    private HookProjectile _activeHook;

    private readonly HashSet<ulong> _hitEnemies = new();
    private readonly CapsuleShape2D _hitShape = new();

    private bool _attackRequested;
    private bool _castRequested;
    private bool _isSwinging;

    private float _cooldownLeft;
    private float _castCooldownLeft;
    private float _swingTime;
    private float _swingAim;
    private float _rodAngle;
    private int _swingDamage;

    private bool HasActiveHook =>
        GodotObject.IsInstanceValid(_activeHook) &&
        !_activeHook.IsQueuedForDeletion();

    public override void _Ready()
    {
        ZIndex = 5;

        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(ProjectileContainer))
        {
            GD.PushError(
                $"{GetPath()}: assign Player Node and Projectile Container in the Inspector."
            );

            SetPhysicsProcess(false);
            SetProcessUnhandledInput(false);
            return;
        }

        HookScene ??= GD.Load<PackedScene>(
            "res://scenes/projectiles/hook_projectile.tscn");
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input.IsActionPressed("melee_attack"))
        {
            if (CanStartAttack() && _cooldownLeft <= 0f)
            {
                _attackRequested = true;
            }

            GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("cast_attack"))
        {
            if (CanStartAttack() && _castCooldownLeft <= 0f)
            {
                _castRequested = true;
            }

            GetViewport().SetInputAsHandled();
        }
    }

    private bool CanStartAttack()
    {
        return GodotObject.IsInstanceValid(PlayerNode) &&
            PlayerNode.IsPlayerMovable &&
            !PlayerNode.IsDashing &&
            !_isSwinging &&
            !HasActiveHook;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        _cooldownLeft = Mathf.Max(0f, _cooldownLeft - dt);
        _castCooldownLeft = Mathf.Max(0f, _castCooldownLeft - dt);

        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !PlayerNode.IsPlayerMovable ||
            PlayerNode.IsDashing)
        {
            _attackRequested = false;
            _castRequested = false;
            _isSwinging = false;
            QueueRedraw();
            return;
        }

        if (_attackRequested)
        {
            _attackRequested = false;

            if (CanStartAttack() && _cooldownLeft <= 0f)
            {
                BeginSwing();
            }
        }

        if (_castRequested)
        {
            _castRequested = false;

            if (CanStartAttack() && _castCooldownLeft <= 0f)
            {
                Cast();
            }
        }

        if (_isSwinging)
        {
            UpdateSwing(dt);
        }
        else if (HasActiveHook)
        {
            _rodAngle =
                (_activeHook.GlobalPosition - GlobalPosition).Angle();
        }
        else
        {
            _rodAngle = GetAimAngle();
        }

        QueueRedraw();
    }

    private float GetAimAngle()
    {
        Vector2 direction = GetGlobalMousePosition() - GlobalPosition;

        return direction.LengthSquared() > 0.01f
            ? direction.Angle()
            : _rodAngle;
    }

    private int GetDamage(
        UpgradeType upgrade,
        int baseDamage,
        int damagePerLevel)
    {
        int level = UpgradesManager.Instance != null
            ? UpgradesManager.Instance.GetLevel(upgrade)
            : 1;

        return Mathf.Max(
            1,
            baseDamage + (level - 1) * damagePerLevel
        );
    }

    private void BeginSwing()
    {
        _isSwinging = true;
        _swingTime = 0f;
        _cooldownLeft = Mathf.Max(0.01f, SwingCooldown);
        _swingAim = GetAimAngle();
        _hitEnemies.Clear();

        _swingDamage = GetDamage(
            UpgradeType.RodStrength,
            BaseMeleeDamage,
            DamagePerRodLevel
        );

        _rodAngle = _swingAim - GetSwingArc() / 2f;
    }

    private void Cast()
    {
        if (HookScene == null ||
            !GodotObject.IsInstanceValid(ProjectileContainer) ||
            !ProjectileContainer.IsInsideTree() ||
            ProjectileContainer.IsQueuedForDeletion())
        {
            return;
        }

        Vector2 direction = Vector2.Right.Rotated(GetAimAngle());

        int damage = GetDamage(
            UpgradeType.HookStrength,
            BaseCastDamage,
            DamagePerHookLevel
        );

        _activeHook = HookScene.Instantiate<HookProjectile>();
        _activeHook.Initialize(PlayerNode, direction, damage);

        ProjectileContainer.AddChild(_activeHook);
        _activeHook.GlobalPosition = GlobalPosition;

        _rodAngle = direction.Angle();
        _castCooldownLeft = Mathf.Max(0.01f, CastCooldown);
    }

    private float GetSwingArc()
    {
        return Mathf.DegToRad(
            Mathf.Clamp(SwingArcDegrees, 1f, 360f)
        );
    }

    private void UpdateSwing(float dt)
    {
        float previousAngle = _rodAngle;

        _swingTime += dt;

        float progress = Mathf.Clamp(
            _swingTime / Mathf.Max(0.01f, SwingDuration),
            0f,
            1f
        );

        float arc = GetSwingArc();
        _rodAngle = _swingAim - arc / 2f + arc * progress;

        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(
                Mathf.Abs(_rodAngle - previousAngle) /
                Mathf.DegToRad(5f)
            )
        );

        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(
                previousAngle,
                _rodAngle,
                (float)i / steps
            );

            CheckSwingHits(angle);
        }

        if (progress >= 1f)
        {
            _isSwinging = false;
        }
    }

    private void CheckSwingHits(float angle)
    {
        float length = Mathf.Max(24f, RodLength);
        float radius = Mathf.Clamp(HitRadius, 1f, length / 2f);

        _hitShape.Radius = radius;
        _hitShape.Height = length;

        Vector2 direction = Vector2.Right.Rotated(angle);
        Vector2 center = GlobalPosition + direction * length / 2f;

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _hitShape,
            Transform = new Transform2D(
                angle - Mathf.Pi / 2f,
                center
            ),
            CollisionMask = 1,
            Exclude = new Godot.Collections.Array<Rid>
            {
                PlayerNode.GetRid()
            }
        };

        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(query, 64))
        {
            if (hit["collider"].AsGodotObject() is not PhysicsBody2D body)
            {
                continue;
            }

            EnemyHealth health =
                body.GetNodeOrNull<EnemyHealth>("EnemyHealth");

            if (health == null || health.IsDead || health.IsInvulnerable)
            {
                continue;
            }

            ulong id = body.GetInstanceId();

            if (_hitEnemies.Contains(id) || !HasClearPath(body))
            {
                continue;
            }

            _hitEnemies.Add(id);
            health.TakeDamage(_swingDamage);
        }
    }

    private bool HasClearPath(PhysicsBody2D enemy)
    {
        var query = PhysicsRayQueryParameters2D.Create(
            GlobalPosition,
            enemy.GlobalPosition
        );

        query.CollisionMask = 1;
        query.Exclude = new Godot.Collections.Array<Rid>
        {
            PlayerNode.GetRid()
        };

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);

        return hit.Count == 0 ||
            hit["collider"].AsGodotObject() == enemy;
    }

    public override void _Draw()
    {
        Vector2 direction = Vector2.Right.Rotated(_rodAngle);
        float length = Mathf.Max(24f, RodLength);

        if (HasActiveHook)
        {
            DrawLine(
                direction * length,
                ToLocal(_activeHook.GlobalPosition),
                new Color(0.85f, 0.9f, 1f),
                1.5f,
                true
            );
        }

        DrawLine(
            direction * 16f,
            direction * length,
            new Color(0.75f, 0.5f, 0.25f),
            5f,
            true
        );

        DrawLine(
            direction * 16f,
            direction * 35f,
            new Color(0.25f, 0.18f, 0.12f),
            8f,
            true
        );

        if (_isSwinging)
        {
            DrawArc(
                Vector2.Zero,
                length,
                _rodAngle - 0.25f,
                _rodAngle,
                12,
                new Color(1f, 0.9f, 0.6f, 0.7f),
                3f,
                true
            );
        }
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_activeHook) &&
            !_activeHook.IsQueuedForDeletion())
        {
            _activeHook.QueueFree();
        }
    }
}
