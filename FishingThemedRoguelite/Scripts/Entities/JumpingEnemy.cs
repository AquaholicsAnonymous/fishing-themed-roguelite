using FishingThemedRoguelite.Systems;
using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Entities;

public partial class JumpingEnemy : CharacterBody2D
{
    [Export] public float Speed = 110f;
    [Export] public float JumpRange = 440f;
    [Export] public float WindupTime = 0.75f;
    [Export] public float JumpDuration = 0.55f;
    [Export] public float JumpHeight = 100f;
    [Export] public float RecoveryTime = 1.1f;
    [Export] public float JumpCooldown = 0.6f;
    [Export] public float LandingRadius = 72f;
    [Export] public int ContactDamage = 1;
    [Export] public int LandingDamage = 1;

    private enum State
    {
        Moving,
        Windup,
        Jumping,
        Recovery
    }

    private State _state = State.Moving;
    private Player _player;
    private GameLoop _gameLoop;
    private Area2D _contactArea;
    private CollisionShape2D _bodyShape;
    private Sprite2D _visual;

    private Color _normalColor;
    private Vector2 _visualStart;
    private Vector2 _jumpStart;
    private Vector2 _landingPosition;

    private float _timer;
    private float _cooldownLeft = 0.8f;

    private readonly List<PhysicsBody2D> _jumpExceptions = new();

    public override void _Ready()
    {
        _gameLoop = GetParent<GameLoop>();
        _player = _gameLoop.GetNode<Player>("Player");
        _contactArea = GetNode<Area2D>("ContactArea");
        _bodyShape = GetNode<CollisionShape2D>("CollisionShape2D");
        _visual = GetNode<Sprite2D>("Visual");

        _normalColor = _visual.SelfModulate;
        _visualStart = _visual.Position;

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
        _timer += dt;
        _cooldownLeft = Mathf.Max(0f, _cooldownLeft - dt);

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
                    _cooldownLeft = JumpCooldown;
                    _visual.SelfModulate = _normalColor;
                }
                break;
        }

        CheckContactDamage();
        QueueRedraw();
    }

    private void UpdateMovement()
    {
        Vector2 offset = _player.GlobalPosition - GlobalPosition;

        Velocity = offset.Normalized() * Speed;
        MoveAndSlide();

        if (_cooldownLeft <= 0f &&
            GlobalPosition.DistanceTo(_player.GlobalPosition) <= JumpRange)
        {
            BeginWindup();
        }
    }

    private void BeginWindup()
    {
        Vector2 motion =
            (_player.GlobalPosition - GlobalPosition)
            .LimitLength(Mathf.Max(0f, JumpRange));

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
        _visual.SelfModulate = Colors.White;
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

        _visual.Position = _visualStart +
            Vector2.Up * Mathf.Sin(progress * Mathf.Pi) * JumpHeight;

        if (progress >= 1f || hit != null)
        {
            Land();
        }
    }

    private void Land()
    {
        EndJumpCollisionExceptions();

        _visual.Position = _visualStart;
        _visual.SelfModulate = _normalColor.Darkened(0.4f);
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
            if (node == this)
            {
                continue;
            }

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
            if (node == this)
            {
                continue;
            }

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

    public override void _Draw()
    {
        bool warning =
            _state == State.Windup || _state == State.Jumping;

        bool impact =
            _state == State.Recovery && _timer < 0.18f;

        if (!warning && !impact)
        {
            return;
        }

        Vector2 center = ToLocal(_landingPosition);
        float radius = Mathf.Max(1f, LandingRadius);

        Color color = impact
            ? new Color(1f, 0.7f, 0.2f)
            : new Color(1f, 0.25f, 0.2f);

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

    public override void _ExitTree()
    {
        EndJumpCollisionExceptions();
    }
}
