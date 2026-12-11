using FishingThemedRoguelite.Generation;
using FishingThemedRoguelite.Systems;
using Godot;
using System.Collections.Generic;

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

    [Export] public Player PlayerNode { get; set; }
    [Export] public GameLoop GameLoopNode { get; set; }
    [Export] public DungeonGenerator DungeonNode { get; set; }

    private const float CellSize = 64f;
    private const float WaypointTolerance = 1f;
    private const int SearchLimit = 20000;

    private enum State
    {
        Moving,
        Windup,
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
    private Sprite2D _visual;
    private PackedScene _orbScene;
    private Color _normalColor;

    private float _stateTimer;
    private float _shotCooldownLeft = 0.8f;
    private float _pathRetryLeft;

    private Vector2 _waypoint;
    private bool _hasWaypoint;

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        _contactArea = GetNodeOrNull<Area2D>("ContactArea");
        _visual = GetNodeOrNull<Sprite2D>("Visual");
        _orbScene = GD.Load<PackedScene>(
            "res://scenes/enemies/enemy_orb.tscn"
        );

        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(GameLoopNode) ||
            _contactArea == null ||
            _visual == null ||
            _orbScene == null)
        {
            GD.PushError(
                $"{GetPath()}: assign Player Node and Game Loop Node, " +
                "and check ContactArea, Visual, and the orb scene."
            );

            SetPhysicsProcess(false);
            return;
        }

        _normalColor = _visual.SelfModulate;

        if (GodotObject.IsInstanceValid(DungeonNode))
        {
            SetCollisionMaskValue(3, true);
        }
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

        _shotCooldownLeft = Mathf.Max(0f, _shotCooldownLeft - dt);
        _pathRetryLeft = Mathf.Max(0f, _pathRetryLeft - dt);

        switch (_state)
        {
            case State.Moving:
                UpdateMovement(dt);
                break;

            case State.Windup:
                Velocity = Vector2.Zero;
                _stateTimer -= dt;

                if (_stateTimer <= 0f)
                {
                    if (GlobalPosition.DistanceTo(PlayerNode.GlobalPosition)
                        <= ShootRange && HasClearShot(GlobalPosition))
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

    private void UpdateMovement(float dt)
    {
        Vector2 offset = PlayerNode.GlobalPosition - GlobalPosition;
        float distance = offset.Length();
        bool clearShot = HasClearShot(GlobalPosition);

        bool needsMovement =
            distance < RetreatDistance ||
            distance > PreferredDistance ||
            !clearShot;

        Velocity = Vector2.Zero;

        if (needsMovement)
        {
            if (GodotObject.IsInstanceValid(DungeonNode))
            {
                if (TryGetDestination(out Vector2 destination))
                {
                    Vector2 movement = destination - GlobalPosition;

                    float movementSpeed = Mathf.Min(
                        Mathf.Max(Speed, 0f),
                        movement.Length() / dt
                    );

                    Velocity = movement.Normalized() * movementSpeed;
                }
            }
            else
            {
                Vector2 direction = offset.Normalized();

                if (direction == Vector2.Zero)
                {
                    direction = Vector2.Right;
                }

                Velocity = direction * Mathf.Max(Speed, 0f);

                if (distance < RetreatDistance)
                {
                    Velocity = -Velocity;
                }
            }
        }
        else
        {
            _hasWaypoint = false;
        }

        MoveAndSlide();

        distance = GlobalPosition.DistanceTo(PlayerNode.GlobalPosition);

        if (distance >= RetreatDistance &&
            distance <= ShootRange &&
            _shotCooldownLeft <= 0f &&
            HasClearShot(GlobalPosition))
        {
            Velocity = Vector2.Zero;
            _state = State.Windup;
            _stateTimer = WindupTime;
            _visual.SelfModulate = Colors.White;
        }
    }

    private bool TryGetDestination(out Vector2 destination)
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

        Vector2I currentCell = WorldToCell(GlobalPosition);

        if (!DungeonNode.IsWalkableCell(currentCell))
        {
            _pathRetryLeft = 0.3f;
            return false;
        }

        Vector2 center = CellToWorld(currentCell);

        if (GlobalPosition.DistanceTo(center) > WaypointTolerance)
        {
            _waypoint = center;
        }
        else
        {
            if (!TryFindNextCell(currentCell, out Vector2I nextCell))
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

    private bool TryFindNextCell(Vector2I start, out Vector2I nextCell)
    {
        nextCell = start;

        Queue<Vector2I> frontier = new();
        Dictionary<Vector2I, Vector2I> previous = new();

        frontier.Enqueue(start);
        previous.Add(start, start);

        Vector2I bestCell = start;
        float bestScore = GetPositionScore(CellToWorld(start));
        float desiredDistance = (RetreatDistance + PreferredDistance) * 0.5f;

        while (frontier.Count > 0 && previous.Count < SearchLimit)
        {
            Vector2I current = frontier.Dequeue();
            Vector2 position = CellToWorld(current);
            float distance = position.DistanceTo(PlayerNode.GlobalPosition);

            bool clearShot =
                distance <= ShootRange &&
                HasClearShot(position);

            float score = Mathf.Abs(distance - desiredDistance);

            if (!clearShot)
            {
                score += Mathf.Max(ShootRange, 1f) * 2f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                bestCell = current;
            }

            if (current != start &&
                distance >= RetreatDistance &&
                distance <= PreferredDistance &&
                clearShot)
            {
                bestCell = current;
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

        if (bestCell == start)
        {
            return false;
        }

        Vector2I step = bestCell;

        while (previous[step] != start)
        {
            step = previous[step];
        }

        nextCell = step;
        return true;
    }

    private float GetPositionScore(Vector2 position)
    {
        float distance = position.DistanceTo(PlayerNode.GlobalPosition);
        float desiredDistance = (RetreatDistance + PreferredDistance) * 0.5f;
        float score = Mathf.Abs(distance - desiredDistance);

        if (distance > ShootRange || !HasClearShot(position))
        {
            score += Mathf.Max(ShootRange, 1f) * 2f;
        }

        return score;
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

    private bool HasClearShot(Vector2 origin)
    {
        var query = PhysicsRayQueryParameters2D.Create(
            origin,
            PlayerNode.GlobalPosition
        );

        query.CollisionMask = 1;
        query.Exclude = new Godot.Collections.Array<Rid>
        {
            GetRid()
        };

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);

        return hit.Count == 0 ||
            hit["collider"].AsGodotObject() == PlayerNode;
    }

    private void Shoot()
    {
        Vector2 direction =
            (PlayerNode.GlobalPosition - GlobalPosition).Normalized();

        if (direction == Vector2.Zero)
        {
            direction = Vector2.Right;
        }

        EnemyOrb orb = _orbScene.Instantiate<EnemyOrb>();

        orb.Initialize(direction, PlayerNode, GameLoopNode, this);

        GameLoopNode.AddChild(orb);
        orb.GlobalPosition = GlobalPosition;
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
}
