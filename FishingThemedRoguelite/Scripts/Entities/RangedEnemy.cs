using FishingThemedRoguelite.Systems;
using Godot;

namespace FishingThemedRoguelite.Entities;

public partial class RangedEnemy : CharacterBody2D
{
    [Export] public float Speed = 170f;
    [Export] public float RetreatDistance = 260f;
    [Export] public float PreferredDistance = 360f;
    [Export] public float ShootRange = 600f;
    [Export] public int ContactDamage = 1;

    [Export] public float WindupTime = 0.45f;
    [Export] public float RecoveryTime = 0.3f;
    [Export] public float ShotCooldown = 1.6f;

    private enum State
    {
        Moving,
        Windup,
        Recovery
    }

    private State _state = State.Moving;
    private Player _player;
    private GameLoop _gameLoop;
    private Area2D _contactArea;
    private Sprite2D _visual;
    private PackedScene _orbScene;

    private Color _normalColor;
    private float _stateTimer;
    private float _shotCooldownLeft = 0.8f;

    public override void _Ready()
    {
        _gameLoop = GetParent<GameLoop>();
        _player = _gameLoop.GetNode<Player>("Player");
        _contactArea = GetNode<Area2D>("ContactArea");
        _visual = GetNode<Sprite2D>("Visual");

        _normalColor = _visual.SelfModulate;
        _orbScene = GD.Load<PackedScene>(
            "res://scenes/enemies/enemy_orb.tscn");

        MotionMode = MotionModeEnum.Floating;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_player.IsPlayerMovable)
        {
            Velocity = Vector2.Zero;
            return;
        }

        float dt = (float)delta;
        _shotCooldownLeft = Mathf.Max(0f, _shotCooldownLeft - dt);

        switch (_state)
        {
            case State.Moving:
                UpdateMovement();
                break;

            case State.Windup:
                Velocity = Vector2.Zero;
                _stateTimer -= dt;

                if (_stateTimer <= 0f)
                {
                    if (HasClearShot())
                    {
                        Shoot();
                    }

                    _visual.SelfModulate = _normalColor;
                    _state = State.Recovery;
                    _stateTimer = RecoveryTime;
                    _shotCooldownLeft = ShotCooldown;
                }
                break;

            case State.Recovery:
                Velocity = Vector2.Zero;
                _stateTimer -= dt;

                if (_stateTimer <= 0f)
                {
                    _state = State.Moving;
                }

                break;
        }

        CheckContactDamage();
    }

    private void UpdateMovement()
    {
        Vector2 offset = _player.GlobalPosition - GlobalPosition;
        float distance = offset.Length();
        Vector2 direction = offset.Normalized();

        if (direction == Vector2.Zero)
        {
            direction = Vector2.Right;
        }

        if (distance < RetreatDistance)
        {
            Velocity = -direction * Speed;
        }
        else if (distance > PreferredDistance)
        {
            Velocity = direction * Speed;
        }
        else
        {
            Velocity = Vector2.Zero;
        }

        MoveAndSlide();

        distance = GlobalPosition.DistanceTo(_player.GlobalPosition);

        if (distance >= RetreatDistance &&
            distance <= ShootRange &&
            _shotCooldownLeft <= 0f &&
            HasClearShot())
        {
            Velocity = Vector2.Zero;
            _state = State.Windup;
            _stateTimer = WindupTime;
            _visual.SelfModulate = Colors.White;
        }
    }

    private bool HasClearShot()
    {
        var query = PhysicsRayQueryParameters2D.Create(
            GlobalPosition,
            _player.GlobalPosition
        );

        query.CollisionMask = 1;
        query.Exclude = new Godot.Collections.Array<Rid>
        {
            GetRid()
        };

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);

        return hit.Count == 0 ||
            hit["collider"].AsGodotObject() == _player;
    }

    private void Shoot()
    {
        Vector2 direction =
            (_player.GlobalPosition - GlobalPosition).Normalized();

        if (direction == Vector2.Zero)
        {
            direction = Vector2.Right;
        }

        EnemyOrb orb = _orbScene.Instantiate<EnemyOrb>();

        orb.Initialize(direction, _player, _gameLoop, this);

        _gameLoop.AddChild(orb);
        orb.GlobalPosition = GlobalPosition;
    }

    private void CheckContactDamage()
    {
        foreach (Node2D body in _contactArea.GetOverlappingBodies())
        {
            if (body == _player)
            {
                _gameLoop.TakeDamage(ContactDamage);
                break;
            }
        }
    }
}
