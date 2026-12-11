using FishingThemedRoguelite.Components;
using FishingThemedRoguelite.Systems;
using Godot;
using System.Collections.Generic;
using FishingThemedRoguelite.Autoloads;

namespace FishingThemedRoguelite.Entities;

public partial class Boss : CharacterBody2D
{
    [Export] public int StartingHealth = 20;
    [Export] public float Speed = 150f;
    [Export] public int ContactDamage = 1;
    [Export] public float JumpAttackDistance = 150f;
    [Export] public float RangedAttackDistance = 400f;
    [Export] public float ShotCooldown = 1.6f;
    [Export] public float WindupTime = 0.75f;
    [Export] public float LandingRadius = 72f;
    [Export] public float JumpDuration = 0.55f;
    [Export] public float JumpHeight = 100f;
    [Export] public float RecoveryTime = 1.1f;
    [Export] public int LandingDamage = 1;
    [Export] public int CatchReward = 5;
    private enum State
    {
        Moving,
        Windup,
        Jumping,
        Recovery
    }

    private State _state = State.Moving;
    private float _timer;
    private Vector2 _landingPosition;
    private HealthComponent _health;
    private Player _player;
    private GameLoop _gameLoop;
    private Area2D _detectionArea;
    private bool _isActive = false;
    private PackedScene _orbScene;
    private float _shotCooldownLeft;
    private Sprite2D _visual;
    private Vector2 _visualStart;
    private Vector2 _jumpStart;
    private CollisionShape2D _bodyShape;
    private readonly List<PhysicsBody2D> _jumpExceptions = new();

    public override void _Ready()
    {
        _gameLoop = GetParent<GameLoop>();
        _player = _gameLoop.GetNode<Player>("Player");
        _health = GetNode<HealthComponent>("HealthComponent");
        _detectionArea = GetNode<Area2D>("DetectionArea");
        _orbScene = GD.Load<PackedScene>("res://scenes/enemies/enemy_orb.tscn");
        _visual = GetNode<Sprite2D>("Visual");
        _visualStart = _visual.Position;
        _bodyShape = GetNode<CollisionShape2D>("CollisionShape2D");

        _detectionArea.BodyEntered += OnBodyEntered;

        _health.CurrentHealth = StartingHealth;

        MotionMode = MotionModeEnum.Floating;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_isActive || !_player.IsPlayerMovable || _health.CurrentHealth <= 0)
        {
            Velocity = Vector2.Zero;
            return;
        }

        float dt = (float)delta;
        _timer += dt;
        _shotCooldownLeft = Mathf.Max(0f, _shotCooldownLeft - dt);

        switch (_state)
        {
            case State.Moving:
                UpdateMovement();
                break;

            case State.Windup:
                Velocity = Vector2.Zero;

                if (_timer >= WindupTime)
                {
                    _state = State.Jumping;
                    _timer = 0f;
                    _jumpStart = GlobalPosition;
                    BeginJumpCollisionExceptions();
                }

                break;

            case State.Jumping:
                UpdateJump();
                break;

            case State.Recovery:
                Velocity = Vector2.Zero;

                if (_timer >= RecoveryTime)
                {
                    _state = State.Moving;
                    _timer = 0f;
                }

                break;
        }

        QueueRedraw();
    }

    private void UpdateMovement()
    {
        float distance = GlobalPosition.DistanceTo(_player.GlobalPosition);

        if (distance >= RangedAttackDistance)
        {
            Velocity = Vector2.Zero;

            if (_shotCooldownLeft <= 0f)
            {
                Shoot();
                _shotCooldownLeft = ShotCooldown;
            }
        }
        else if (distance >= JumpAttackDistance)
        {
            BeginWindup();
        }
        else
        {
            ChasePlayer();
        }
    }

    private void ChasePlayer()
    {
        Vector2 direction = Enemy.GetChaseDirection(
            GlobalPosition, _player.GlobalPosition);

        Velocity = direction * Speed;
        MoveAndSlide();

        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision2D collision = GetSlideCollision(i);

            if (collision.GetCollider() == _player)
            {
                _gameLoop.TakeDamage(ContactDamage);
                break;
            }
        }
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

    private void BeginWindup()
    {
        Vector2 motion = _player.GlobalPosition - GlobalPosition;

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _bodyShape.Shape,
            Transform = _bodyShape.GlobalTransform,
            Motion = motion,
            CollisionMask = CollisionMask,
            Exclude = GetJumpExclusions()
        };

        float[] travel =
            GetWorld2D().DirectSpaceState.CastMotion(query);

        _landingPosition = GlobalPosition + motion * travel[0];
        _state = State.Windup;
        _timer = 0f;
        Velocity = Vector2.Zero;
    }

    private void UpdateJump()
    {
        float progress = Mathf.Clamp(
            _timer / Mathf.Max(0.01f, JumpDuration),
            0f,
            1f
        );

        Vector2 nextPosition =
            _jumpStart.Lerp(_landingPosition, progress);

        KinematicCollision2D hit =
            MoveAndCollide(nextPosition - GlobalPosition);

        _visual.Position = _visualStart + Vector2.Up * Mathf.Sin(progress * Mathf.Pi) * JumpHeight;

        if (progress >= 1f || hit != null)
        {
            Land();
        }
    }

    private void Land()
    {
        EndJumpCollisionExceptions();

        _visual.Position = _visualStart;
        _landingPosition = GlobalPosition;
        _state = State.Recovery;
        _timer = 0f;
        Velocity = Vector2.Zero;

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D
            {
                Radius = Mathf.Max(1f, LandingRadius)
            },
            Transform = new Transform2D(0f, GlobalPosition),
            CollisionMask = _player.CollisionLayer,
            Exclude = new Godot.Collections.Array<Rid>
            {
                GetRid()
            }
        };

        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(query))
        {
            if (hit["collider"].AsGodotObject() == _player)
            {
                _gameLoop.TakeDamage(LandingDamage);
                break;
            }
        }
    }

    private Godot.Collections.Array<Rid> GetJumpExclusions()
    {
        var exclusions = new Godot.Collections.Array<Rid>
        {
            GetRid(),
            _player.GetRid()
        };

        foreach (Node node in _gameLoop.FindChildren(
            "*", "CharacterBody2D", true, false))
        {
            if (node is Enemy ||
                node is RangedEnemy ||
                node is JumpingEnemy)
            {
                exclusions.Add(((PhysicsBody2D)node).GetRid());
            }
        }

        return exclusions;
    }

    private void BeginJumpCollisionExceptions()
    {
        _jumpExceptions.Clear();

        foreach (Node node in _gameLoop.FindChildren(
            "*", "CharacterBody2D", true, false))
        {
            if (node is Player ||
                node is Enemy ||
                node is RangedEnemy ||
                node is JumpingEnemy)
            {
                var body = (PhysicsBody2D)node;

                if (!GetCollisionExceptions().Contains(body))
                {
                    AddCollisionExceptionWith(body);
                    _jumpExceptions.Add(body);
                }
            }
        }
    }

    private void EndJumpCollisionExceptions()
    {
        foreach (PhysicsBody2D body in _jumpExceptions)
        {
            if (GodotObject.IsInstanceValid(body))
            {
                RemoveCollisionExceptionWith(body);
            }
        }

        _jumpExceptions.Clear();
    }

    public override void _ExitTree()
    {
        EndJumpCollisionExceptions();
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body == _player)
        {
            _isActive = true;
        }
    }

    public override void _Draw()
    {
        if (_state != State.Windup && _state != State.Jumping)
        {
            return;
        }

        Vector2 center = ToLocal(_landingPosition);
        float radius = Mathf.Max(1f, LandingRadius);
        Color color = new Color(1f, 0.25f, 0.2f);

        DrawCircle(center, radius, new Color(color, 0.2f));

        DrawArc(
            center, radius, 0f, Mathf.Tau,
            64, color, 3f, true
        );

        DrawLine(
            center + Vector2.Left * 8f,
            center + Vector2.Right * 8f,
            color,
            2f
        );

        DrawLine(
            center + Vector2.Up * 8f,
            center + Vector2.Down * 8f,
            color,
            2f
        );
    }

    public static int? CalculateDefeatReward(int previousHealth, int remainingHealth, int catchReward)
    {
        if (previousHealth > 0 && remainingHealth <= 0)
        {
            return catchReward;
        }

        return null;
    }

    public void TakeDamage(int amount)
    {
        int previousHealth = _health.CurrentHealth;

        if (amount <= 0 || previousHealth <= 0)
        {
            return;
        }

        _health.CurrentHealth = HealthComponent.CalculateRemainingHealth(
            previousHealth, amount);

        int? reward = CalculateDefeatReward(
            previousHealth, _health.CurrentHealth, CatchReward);

        if (reward is int catches)
        {
            for (int i = 0; i < catches; i++)
            {
                GameStatsManager.Instance.RegisterCatch();
            }

            _gameLoop.WinGame();
            QueueFree();
        }
    }
}