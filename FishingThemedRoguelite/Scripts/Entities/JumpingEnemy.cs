using FishingThemedRoguelite.Generation;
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

    [Export] public Player PlayerNode { get; set; }
    [Export] public GameLoop GameLoopNode { get; set; }
    [Export] public DungeonGenerator DungeonNode { get; set; }

    private const float CellSize = 64f;
    private const float WaypointTolerance = 1f;
    private const int SearchLimit = 20000;
    private const uint PitLayer = 4;

    private enum State
    {
        Moving,
        Windup,
        Jumping,
        Recovery
    }

    private static readonly Vector2I[] Directions =
    {
        Vector2I.Up,
        Vector2I.Down,
        Vector2I.Left,
        Vector2I.Right,
        new Vector2I(-1, -1),
        new Vector2I(1, -1),
        new Vector2I(-1, 1),
        new Vector2I(1, 1)
    };

    private State _state = State.Moving;
    private Area2D _contactArea;
    private CollisionShape2D _bodyShape;
    private Sprite2D _visual;

    private Color _normalColor;
    private Vector2 _visualStart;
    private Vector2 _jumpStart;
    private Vector2 _landingPosition;
    private Vector2 _lastSafePosition;
    private Vector2 _waypoint;

    private float _timer;
    private float _cooldownLeft = 0.8f;
    private float _pathRetryLeft;
    private bool _hasWaypoint;
    private bool _airborne;
    private uint _groundMask;

    private readonly List<PhysicsBody2D> _jumpExceptions = new();

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        _contactArea = GetNodeOrNull<Area2D>("ContactArea");
        _bodyShape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
        _visual = GetNodeOrNull<Sprite2D>("Visual");

        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(GameLoopNode) ||
            _contactArea == null ||
            _bodyShape?.Shape == null ||
            _visual == null)
        {
            GD.PushError(
                $"{GetPath()}: assign Player Node and Game Loop Node, " +
                "and check ContactArea, CollisionShape2D, and Visual."
            );

            SetPhysicsProcess(false);
            return;
        }

        _normalColor = _visual.SelfModulate;
        _visualStart = _visual.Position;

        if (GodotObject.IsInstanceValid(DungeonNode))
        {
            SetCollisionMaskValue(3, true);
        }

        _groundMask = CollisionMask;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(GameLoopNode) ||
            !PlayerNode.IsPlayerMovable)
        {
            Velocity = Vector2.Zero;
            return;
        }

        float dt = Mathf.Max((float)delta, 0.0001f);

        _timer += dt;
        _cooldownLeft = Mathf.Max(0f, _cooldownLeft - dt);
        _pathRetryLeft = Mathf.Max(0f, _pathRetryLeft - dt);

        switch (_state)
        {
            case State.Moving:
                UpdateMovement(dt);
                break;

            case State.Windup:
                Velocity = Vector2.Zero;

                if (_timer >= WindupTime)
                {
                    if (IsSafeLanding(_landingPosition))
                    {
                        BeginJump();
                    }
                    else
                    {
                        _state = State.Moving;
                        _cooldownLeft = 0.3f;
                        _visual.SelfModulate = _normalColor;
                    }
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

        ReleaseSeparatedJumpExceptions();
        CheckContactDamage();
        QueueRedraw();
    }

    private void UpdateMovement(float dt)
    {
        float distance = GlobalPosition.DistanceTo(PlayerNode.GlobalPosition);

        if (_cooldownLeft <= 0f && distance <= JumpRange)
        {
            if (TryFindLanding(out Vector2 landing))
            {
                _landingPosition = landing;
                _state = State.Windup;
                _timer = 0f;
                _hasWaypoint = false;
                Velocity = Vector2.Zero;
                _visual.SelfModulate = Colors.White;
                return;
            }

            _cooldownLeft = 0.3f;
        }

        Vector2 destination = PlayerNode.GlobalPosition;

        if (GodotObject.IsInstanceValid(DungeonNode))
        {
            if (!TryGetGroundDestination(out destination))
            {
                Velocity = Vector2.Zero;
                return;
            }
        }

        Vector2 offset = destination - GlobalPosition;

        float movementSpeed = Mathf.Min(
            Mathf.Max(Speed, 0f),
            offset.Length() / dt
        );

        Velocity = offset.Normalized() * movementSpeed;
        MoveAndSlide();
    }

    private bool TryFindLanding(out Vector2 landing)
    {
        landing = GlobalPosition;

        Vector2 motion = (PlayerNode.GlobalPosition - GlobalPosition)
            .LimitLength(Mathf.Max(0f, JumpRange));

        float length = motion.Length();

        if (length < 1f)
        {
            return IsSafeLanding(GlobalPosition);
        }

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _bodyShape.Shape,
            Transform = _bodyShape.GlobalTransform,
            Motion = motion,
            CollisionMask = _groundMask & ~PitLayer,
            Exclude = GetJumpExclusions(),
            Margin = 1f
        };

        float[] travel = GetWorld2D().DirectSpaceState.CastMotion(query);
        float safeFraction = travel.Length > 0 ? travel[0] : 0f;
        float allowedDistance = length * safeFraction;

        if (safeFraction < 1f)
        {
            allowedDistance = Mathf.Max(0f, allowedDistance - 2f);
        }

        Vector2 direction = motion.Normalized();

        for (float distance = allowedDistance; distance >= 0f; distance -= 8f)
        {
            Vector2 candidate = GlobalPosition + direction * distance;

            if (!IsSafeLanding(candidate))
            {
                continue;
            }

            if (distance < 16f &&
                GlobalPosition.DistanceTo(PlayerNode.GlobalPosition)
                > LandingRadius)
            {
                return false;
            }

            landing = candidate;
            return true;
        }

        return false;
    }

    private bool IsSafeLanding(Vector2 position)
    {
        if (GodotObject.IsInstanceValid(DungeonNode) &&
            !DungeonNode.IsWalkableCell(WorldToCell(position)))
        {
            return false;
        }

        Transform2D transform = _bodyShape.GlobalTransform;
        transform.Origin += position - GlobalPosition;

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _bodyShape.Shape,
            Transform = transform,
            CollisionMask = _groundMask,
            Exclude = GetJumpExclusions(),
            Margin = 1f
        };

        return GetWorld2D().DirectSpaceState
            .IntersectShape(query, 1).Count == 0;
    }

    private void BeginJump()
    {
        _jumpStart = GlobalPosition;
        _lastSafePosition = GlobalPosition;
        _state = State.Jumping;
        _timer = 0f;

        _groundMask = CollisionMask;
        CollisionMask = _groundMask & ~PitLayer;
        _airborne = true;

        foreach (PhysicsBody2D body in GetJumpBodies())
        {
            if (!GetCollisionExceptions().Contains(body))
            {
                AddCollisionExceptionWith(body);
                _jumpExceptions.Add(body);
            }
        }
    }

    private void UpdateJump()
    {
        float progress = Mathf.Clamp(
            _timer / Mathf.Max(0.01f, JumpDuration),
            0f,
            1f
        );

        Vector2 nextPosition = _jumpStart.Lerp(_landingPosition, progress);

        KinematicCollision2D hit = MoveAndCollide(
            nextPosition - GlobalPosition
        );

        _visual.Position = _visualStart +
            Vector2.Up * Mathf.Sin(progress * Mathf.Pi) * JumpHeight;

        if (IsSafeLanding(GlobalPosition))
        {
            _lastSafePosition = GlobalPosition;
        }

        if (progress >= 1f || hit != null)
        {
            Land();
        }
    }

    private void Land()
    {
        if (!IsSafeLanding(GlobalPosition))
        {
            GlobalPosition = _lastSafePosition;
        }

        RestoreGroundCollisions();

        _visual.Position = _visualStart;
        _visual.SelfModulate = _normalColor.Darkened(0.4f);
        _landingPosition = GlobalPosition;

        _state = State.Recovery;
        _timer = 0f;
        _hasWaypoint = false;
        Velocity = Vector2.Zero;

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D
            {
                Radius = Mathf.Max(1f, LandingRadius)
            },
            Transform = new Transform2D(0f, GlobalPosition),
            CollisionMask = PlayerNode.CollisionLayer,
            Exclude = new Godot.Collections.Array<Rid>
            {
                GetRid()
            }
        };

        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(query))
        {
            if (hit["collider"].AsGodotObject() == PlayerNode)
            {
                GameLoopNode.TakeDamage(LandingDamage);
                break;
            }
        }
    }

    private List<PhysicsBody2D> GetJumpBodies()
    {
        List<PhysicsBody2D> bodies = new();

        if (GodotObject.IsInstanceValid(PlayerNode))
        {
            bodies.Add(PlayerNode);
        }

        foreach (Node node in GameLoopNode.FindChildren(
            "*", "CharacterBody2D", true, false))
        {
            if (node is PhysicsBody2D body &&
                body != this &&
                !bodies.Contains(body))
            {
                bodies.Add(body);
            }
        }

        return bodies;
    }

    private Godot.Collections.Array<Rid> GetJumpExclusions()
    {
        var exclusions = new Godot.Collections.Array<Rid>
        {
            GetRid()
        };

        foreach (PhysicsBody2D body in GetJumpBodies())
        {
            exclusions.Add(body.GetRid());
        }

        foreach (PhysicsBody2D body in GetCollisionExceptions())
        {
            if (GodotObject.IsInstanceValid(body) &&
                !exclusions.Contains(body.GetRid()))
            {
                exclusions.Add(body.GetRid());
            }
        }

        return exclusions;
    }

    private void RestoreGroundCollisions()
    {
        if (_airborne)
        {
            CollisionMask = _groundMask;
            _airborne = false;
        }
    }

    private void ReleaseSeparatedJumpExceptions()
    {
        if (_airborne || _jumpExceptions.Count == 0)
        {
            return;
        }

        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _bodyShape.Shape,
            Transform = _bodyShape.GlobalTransform,
            CollisionMask = uint.MaxValue,
            CollideWithBodies = true,
            CollideWithAreas = false,
            Margin = 2f,
            Exclude = new Godot.Collections.Array<Rid>
            {
                GetRid()
            }
        };

        HashSet<ulong> overlappingBodies = new();

        foreach (var hit in GetWorld2D().DirectSpaceState
            .IntersectShape(query, 256))
        {
            if (hit["collider"].AsGodotObject() is PhysicsBody2D body)
            {
                overlappingBodies.Add(body.GetInstanceId());
            }
        }

        for (int i = _jumpExceptions.Count - 1; i >= 0; i--)
        {
            PhysicsBody2D body = _jumpExceptions[i];

            if (!GodotObject.IsInstanceValid(body))
            {
                _jumpExceptions.RemoveAt(i);
                continue;
            }

            if (overlappingBodies.Contains(body.GetInstanceId()))
            {
                continue;
            }

            RemoveCollisionExceptionWith(body);
            _jumpExceptions.RemoveAt(i);
        }
    }

    private void ClearJumpExceptions()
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

    private bool TryGetGroundDestination(out Vector2 destination)
    {
        destination = GlobalPosition;

        if (_hasWaypoint)
        {
            if (GlobalPosition.DistanceTo(_waypoint) > WaypointTolerance)
            {
                destination = _waypoint;
                return true;
            }

            _hasWaypoint = false;
        }

        if (_pathRetryLeft > 0f)
        {
            return false;
        }

        Vector2I start = WorldToCell(GlobalPosition);
        Vector2I goal = WorldToCell(PlayerNode.GlobalPosition);

        if (!DungeonNode.IsWalkableCell(start) ||
            !DungeonNode.IsWalkableCell(goal))
        {
            _pathRetryLeft = 0.3f;
            return false;
        }

        if (start == goal)
        {
            destination = PlayerNode.GlobalPosition;
            return true;
        }

        Vector2 center = CellToWorld(start);

        if (GlobalPosition.DistanceTo(center) > WaypointTolerance)
        {
            _waypoint = center;
        }
        else
        {
            if (!TryFindNextCell(start, goal, out Vector2I nextCell))
            {
                _pathRetryLeft = 0.3f;
                return false;
            }

            _waypoint = CellToWorld(nextCell);
        }

        _hasWaypoint = true;
        destination = _waypoint;
        return true;
    }

    private bool TryFindNextCell(
        Vector2I start,
        Vector2I goal,
        out Vector2I nextCell)
    {
        nextCell = start;

        Queue<Vector2I> frontier = new();
        Dictionary<Vector2I, Vector2I> previous = new();

        frontier.Enqueue(start);
        previous.Add(start, start);

        bool found = false;

        while (frontier.Count > 0 && previous.Count < SearchLimit)
        {
            Vector2I current = frontier.Dequeue();

            if (current == goal)
            {
                found = true;
                break;
            }

            foreach (Vector2I direction in Directions)
            {
                Vector2I neighbor = current + direction;

                if (previous.ContainsKey(neighbor) ||
                    !CanMoveBetweenCells(current, direction))
                {
                    continue;
                }

                previous.Add(neighbor, current);
                frontier.Enqueue(neighbor);
            }
        }

        if (!found)
        {
            return false;
        }

        Vector2I step = goal;

        while (previous[step] != start)
        {
            step = previous[step];
        }

        nextCell = step;
        return true;
    }

    private bool CanMoveBetweenCells(
        Vector2I current,
        Vector2I direction)
    {
        if (!DungeonNode.IsWalkableCell(current + direction))
        {
            return false;
        }

        if (direction.X != 0 && direction.Y != 0)
        {
            Vector2I horizontal = current + new Vector2I(direction.X, 0);
            Vector2I vertical = current + new Vector2I(0, direction.Y);

            if (!DungeonNode.IsWalkableCell(horizontal) ||
                !DungeonNode.IsWalkableCell(vertical))
            {
                return false;
            }
        }

        return true;
    }

    private Vector2I WorldToCell(Vector2 worldPosition)
    {
        Vector2 localPosition = DungeonNode.ToLocal(worldPosition);

        return new Vector2I(
            Mathf.FloorToInt(localPosition.X / CellSize),
            Mathf.FloorToInt(localPosition.Y / CellSize)
        );
    }

    private Vector2 CellToWorld(Vector2I cell)
    {
        return DungeonNode.ToGlobal(new Vector2(
            (cell.X + 0.5f) * CellSize,
            (cell.Y + 0.5f) * CellSize
        ));
    }

    private void CheckContactDamage()
    {
        foreach (Node2D body in _contactArea.GetOverlappingBodies())
        {
            if (body == PlayerNode)
            {
                GameLoopNode.TakeDamage(ContactDamage);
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
        DrawArc(center, radius, 0f, Mathf.Tau, 64, color, 3f, true);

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
        RestoreGroundCollisions();
        ClearJumpExceptions();
    }
}
