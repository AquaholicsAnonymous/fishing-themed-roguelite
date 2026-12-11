using FishingThemedRoguelite.Entities;
using FishingThemedRoguelite.Generation;
using Godot;

namespace FishingThemedRoguelite.Components;

public partial class CatchDrop : Node
{
    [Export] public EnemyHealth HealthNode { get; set; }
    [Export] public Node2D EnemyNode { get; set; }
    [Export] public Node2D DropContainer { get; set; }
    [Export] public DungeonGenerator DungeonNode { get; set; }

    [Export] public int MinimumCatches = 1;
    [Export] public int MaximumCatches = 1;

    private const float CellSize = 64f;
    private const int SearchRadius = 8;

    private readonly RandomNumberGenerator _random = new();
    private bool _dropped;

    public override void _Ready()
    {
        _random.Randomize();

        if (!GodotObject.IsInstanceValid(HealthNode) ||
            !GodotObject.IsInstanceValid(EnemyNode) ||
            !GodotObject.IsInstanceValid(DropContainer))
        {
            GD.PushError(
                $"{GetPath()}: assign Health Node, Enemy Node, " +
                "and Drop Container."
            );

            return;
        }

        HealthNode.Died += OnEnemyDied;
    }

    private void OnEnemyDied()
    {
        if (_dropped)
        {
            return;
        }

        _dropped = true;

        if (!GodotObject.IsInstanceValid(EnemyNode) ||
            !GodotObject.IsInstanceValid(DropContainer) ||
            DropContainer.IsQueuedForDeletion())
        {
            return;
        }

        int minimum = Mathf.Max(0, MinimumCatches);
        int maximum = Mathf.Max(minimum, MaximumCatches);
        int count = _random.RandiRange(minimum, maximum);

        if (count == 0)
        {
            return;
        }

        if (!TryGetDropPosition(out Vector2 dropPosition))
        {
            GD.PushWarning(
                $"{GetPath()}: no nearby floor was available for catches."
            );

            return;
        }

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Vector2.Zero;

            if (count > 1)
            {
                float angle = Mathf.Tau * i / count;
                offset = Vector2.FromAngle(angle) * 8f;
            }

            CatchPickup pickup = new()
            {
                Name = "CatchPickup",
                Position = DropContainer.ToLocal(dropPosition + offset)
            };

            DropContainer.CallDeferred(Node.MethodName.AddChild, pickup);
        }
    }

    private bool TryGetDropPosition(out Vector2 position)
    {
        position = EnemyNode.GlobalPosition;

        if (!GodotObject.IsInstanceValid(DungeonNode))
        {
            return true;
        }

        Vector2 localPosition = DungeonNode.ToLocal(position);

        Vector2I origin = new(
            Mathf.FloorToInt(localPosition.X / CellSize),
            Mathf.FloorToInt(localPosition.Y / CellSize)
        );

        bool found = false;
        float bestDistance = float.PositiveInfinity;
        Vector2 bestPosition = position;

        for (int y = -SearchRadius; y <= SearchRadius; y++)
        {
            for (int x = -SearchRadius; x <= SearchRadius; x++)
            {
                Vector2I cell = origin + new Vector2I(x, y);

                if (!DungeonNode.IsWalkableCell(cell))
                {
                    continue;
                }

                Vector2 candidate = DungeonNode.ToGlobal(new Vector2(
                    (cell.X + 0.5f) * CellSize,
                    (cell.Y + 0.5f) * CellSize
                ));

                float distance = position.DistanceSquaredTo(candidate);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestPosition = candidate;
                    found = true;
                }
            }
        }

        position = bestPosition;
        return found;
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(HealthNode))
        {
            HealthNode.Died -= OnEnemyDied;
        }
    }
}
