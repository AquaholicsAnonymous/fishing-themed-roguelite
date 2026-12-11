using FishingThemedRoguelite.Generation;
using FishingThemedRoguelite.Systems;
using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Entities;

public partial class Enemy : CharacterBody2D
{
    [Export] public float Speed = 150f;
    [Export] public Player PlayerNode { get; set; }
    [Export] public GameLoop GameLoopNode { get; set; }
    [Export] public DungeonGenerator DungeonNode { get; set; }

    private const float CellSize = 64f;
    private const float WaypointTolerance = 1f;
    private const int SearchLimit = 20000;

    private Vector2 _waypoint;
    private bool _hasWaypoint;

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

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;

        if (!GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(GameLoopNode))
        {
            GD.PushError(
                $"{GetPath()}: assign Player Node and Game Loop Node."
            );

            SetPhysicsProcess(false);
            return;
        }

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

        Vector2 destination = PlayerNode.GlobalPosition;

        if (GodotObject.IsInstanceValid(DungeonNode))
        {
            if (!TryGetDestination(out destination))
            {
                Velocity = Vector2.Zero;
                return;
            }
        }

        Vector2 offset = destination - GlobalPosition;
        float distance = offset.Length();
        float dt = Mathf.Max((float)delta, 0.0001f);
        float movementSpeed = Mathf.Min(
            Mathf.Max(Speed, 0f),
            distance / dt
        );

        Velocity = offset.Normalized() * movementSpeed;
        MoveAndSlide();

        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            KinematicCollision2D collision = GetSlideCollision(i);

            if (collision.GetCollider() == PlayerNode)
            {
                GameLoopNode.TakeDamage(1);
                break;
            }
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

        Vector2I currentCell = WorldToCell(GlobalPosition);
        Vector2I playerCell = WorldToCell(PlayerNode.GlobalPosition);

        if (!DungeonNode.IsWalkableCell(currentCell) ||
            !DungeonNode.IsWalkableCell(playerCell))
        {
            return false;
        }

        if (currentCell == playerCell)
        {
            destination = PlayerNode.GlobalPosition;
            return true;
        }

        Vector2 currentCenter = CellToWorld(currentCell);

        if (GlobalPosition.DistanceTo(currentCenter) > WaypointTolerance)
        {
            _waypoint = currentCenter;
            _hasWaypoint = true;
            destination = _waypoint;
            return true;
        }

        if (!TryFindNextCell(currentCell, playerCell, out Vector2I nextCell))
        {
            return false;
        }

        _waypoint = CellToWorld(nextCell);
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
        Vector2I destination = current + direction;

        if (!DungeonNode.IsWalkableCell(destination))
        {
            return false;
        }

        if (direction.X != 0 && direction.Y != 0)
        {
            Vector2I horizontalNeighbor = current +
                new Vector2I(direction.X, 0);

            Vector2I verticalNeighbor = current +
                new Vector2I(0, direction.Y);

            if (!DungeonNode.IsWalkableCell(horizontalNeighbor) ||
                !DungeonNode.IsWalkableCell(verticalNeighbor))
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
        Vector2 localPosition = new(
            (cell.X + 0.5f) * CellSize,
            (cell.Y + 0.5f) * CellSize
        );

        return DungeonNode.ToGlobal(localPosition);
    }

    public static Vector2 GetChaseDirection(
        Vector2 enemyPosition,
        Vector2 playerPosition)
    {
        return (playerPosition - enemyPosition).Normalized();
    }
}
