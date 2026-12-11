using FishingThemedRoguelite.Components;
using FishingThemedRoguelite.Entities;
using FishingThemedRoguelite.Systems;
using Godot;

namespace FishingThemedRoguelite.Generation;

public partial class BossRoomController : Node2D
{
    [Export] public DungeonGenerator DungeonNode { get; set; }
    [Export] public Player PlayerNode { get; set; }
    [Export] public GameLoop GameLoopNode { get; set; }
    [Export] public PackedScene BossScene { get; set; }
    [Export] public PackedScene BarrierScene { get; set; }

    private const float CellSize = 64f;
    private const float ExitDistance = 80f;

    private Rect2 _roomBounds;
    private Vector2 _exitPosition;
    private RoomBarrier _barrier;
    private EnemyHealth _bossHealth;
    private Label _exitLabel;

    private bool _initialized;
    private bool _started;
    private bool _completed;
    private bool _exitReady;
    private bool _leaving;

    public override void _Ready()
    {
        ZIndex = 6;
        Callable.From(InitializeRoom).CallDeferred();
    }

    private void InitializeRoom()
    {
        if (!GodotObject.IsInstanceValid(DungeonNode) ||
            !GodotObject.IsInstanceValid(PlayerNode) ||
            !GodotObject.IsInstanceValid(GameLoopNode))
        {
            GD.PushError(
                "BossRoomController: assign Dungeon Node, Player Node, " +
                "and Game Loop Node."
            );
            return;
        }

        if (DungeonNode.Rooms.Count < 2)
        {
            GD.PushError("The boss encounter needs at least two rooms.");
            return;
        }

        BossScene ??= GD.Load<PackedScene>(
            "res://scenes/enemies/boss.tscn"
        );

        BarrierScene ??= GD.Load<PackedScene>(
            "res://scenes/world/room_barrier.tscn"
        );

        if (BossScene == null || BarrierScene == null)
        {
            GD.PushError("BossRoomController: assign both scene resources.");
            return;
        }

        Node probe = BossScene.Instantiate();

        bool validBoss = probe is Boss &&
            probe.GetNodeOrNull<EnemyHealth>("EnemyHealth") != null &&
            probe.GetNodeOrNull<CatchDrop>("CatchDrop") != null;

        probe.Free();

        if (!validBoss)
        {
            GD.PushError(
                "Boss scene needs Boss.cs, EnemyHealth, and CatchDrop."
            );
            return;
        }

        Node barrierProbe = BarrierScene.Instantiate();
        bool validBarrier = barrierProbe is RoomBarrier;
        barrierProbe.Free();

        if (!validBarrier)
        {
            GD.PushError("Attach RoomBarrier.cs to the barrier scene root.");
            return;
        }

        int last = DungeonNode.Rooms.Count - 1;
        Rect2I room = DungeonNode.Rooms[last];

        _roomBounds = new Rect2(
            new Vector2(room.Position.X, room.Position.Y) * CellSize,
            new Vector2(room.Size.X, room.Size.Y) * CellSize
        );

        _exitPosition = DungeonNode.GetRoomWorldCenter(last);

        CreateBarrier(room, DungeonNode.Rooms[last - 1]);

        _exitLabel = new Label
        {
            Text = "E: Finish run",
            Position = ToLocal(_exitPosition) + new Vector2(-110f, -72f),
            Size = new Vector2(220f, 40f),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };

        _exitLabel.AddThemeFontSizeOverride("font_size", 20);
        AddChild(_exitLabel);

        _initialized = true;
    }

    private void CreateBarrier(Rect2I room, Rect2I previousRoom)
    {
        Vector2I center = new(
            room.Position.X + room.Size.X / 2,
            room.Position.Y + room.Size.Y / 2
        );

        Vector2I previousCenter = new(
            previousRoom.Position.X + previousRoom.Size.X / 2,
            previousRoom.Position.Y + previousRoom.Size.Y / 2
        );

        Vector2 position;
        bool horizontal;

        if (previousCenter.X != center.X)
        {
            bool left = previousCenter.X < center.X;
            float edge = left ? room.Position.X : room.End.X;

            position = new Vector2(
                edge * CellSize + (left ? -CellSize : CellSize),
                (center.Y + 0.5f) * CellSize
            );

            horizontal = false;
        }
        else
        {
            bool above = previousCenter.Y < center.Y;
            float edge = above ? room.Position.Y : room.End.Y;

            position = new Vector2(
                (center.X + 0.5f) * CellSize,
                edge * CellSize + (above ? -CellSize : CellSize)
            );

            horizontal = true;
        }

        _barrier = BarrierScene.Instantiate<RoomBarrier>();
        _barrier.StartsLocked = false;
        _barrier.BarrierSize = new Vector2(192f, 24f);

        _barrier.Position = ToLocal(DungeonNode.ToGlobal(position));
        _barrier.Rotation = DungeonNode.GlobalRotation - GlobalRotation +
            (horizontal ? 0f : Mathf.Pi * 0.5f);

        AddChild(_barrier);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_initialized ||
            _started ||
            !GodotObject.IsInstanceValid(PlayerNode) ||
            !PlayerNode.IsPlayerMovable)
        {
            return;
        }

        Vector2 playerPosition = DungeonNode.ToLocal(
            PlayerNode.GlobalPosition
        );

        if (_roomBounds.HasPoint(playerPosition))
        {
            _started = true;
            Callable.From(SpawnBoss).CallDeferred();
        }
    }

    private void SpawnBoss()
    {
        if (!IsInsideTree() ||
            !GodotObject.IsInstanceValid(PlayerNode) ||
            !PlayerNode.IsPlayerMovable)
        {
            return;
        }

        Boss boss = BossScene.Instantiate<Boss>();
        boss.PlayerNode = PlayerNode;
        boss.GameLoopNode = GameLoopNode;
        boss.Position = GameLoopNode.ToLocal(_exitPosition);

        _bossHealth = boss.GetNode<EnemyHealth>("EnemyHealth");

        CatchDrop drop = boss.GetNode<CatchDrop>("CatchDrop");
        drop.HealthNode = _bossHealth;
        drop.EnemyNode = boss;
        drop.DropContainer = GameLoopNode;
        drop.DungeonNode = DungeonNode;
        drop.MinimumCatches = 3;
        drop.MaximumCatches = 5;

        _bossHealth.Died += OnBossDied;

        _barrier.SetLocked(true);
        GameLoopNode.AddChild(boss);
        boss.Activate();

        GD.Print("Boss encounter started.");
    }

    private void OnBossDied()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        Callable.From(OpenExit).CallDeferred();
    }

    private void OpenExit()
    {
        if (!IsInsideTree())
        {
            return;
        }

        _barrier.SetLocked(false);

        foreach (Node node in GameLoopNode.FindChildren(
            "*", "CharacterBody2D", true, false))
        {
            if (node is EnemyOrb orb)
            {
                orb.QueueFree();
            }
        }

        _exitReady = true;
        _exitLabel.Show();
        QueueRedraw();

        GD.Print("Boss defeated. Collect your catches, then use the exit.");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_exitReady ||
            _leaving ||
            !GodotObject.IsInstanceValid(PlayerNode) ||
            !PlayerNode.IsPlayerMovable ||
            PlayerNode.IsDashing)
        {
            return;
        }

        if (!@event.IsActionPressed("interact") ||
            PlayerNode.GlobalPosition.DistanceTo(_exitPosition) > ExitDistance)
        {
            return;
        }

        _leaving = true;
        GetViewport().SetInputAsHandled();
        GameLoopNode.WinGame();
    }

    public override void _Draw()
    {
        if (!_exitReady)
        {
            return;
        }

        Vector2 center = ToLocal(_exitPosition);
        Color color = new("#70F0A0");

        DrawCircle(center, 40f, new Color(color, 0.25f));
        DrawArc(center, 40f, 0f, Mathf.Tau, 64, color, 4f, true);
        DrawCircle(center, 12f, color);
    }

    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_bossHealth))
        {
            _bossHealth.Died -= OnBossDied;
        }
    }
}
