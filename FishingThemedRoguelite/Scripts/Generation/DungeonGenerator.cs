using FishingThemedRoguelite.Components;
using FishingThemedRoguelite.Entities;
using FishingThemedRoguelite.Systems;
using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Generation;

public partial class DungeonGenerator : Node2D
{
    [Export] public Node2D PlayerNode { get; set; }
    [Export] public GameLoop GameLoopNode { get; set; }

    [Export(PropertyHint.Range, "1,20,1")]
    public int RoomCount { get; set; } = 6;

    [Export] public int GenerationSeed { get; set; }
    [Export] public bool EnablePits { get; set; } = true;

    [Export(PropertyHint.Range, "0,1,0.05")]
    public float PitRoomChance { get; set; } = 0.8f;

    [Export(PropertyHint.Range, "1,4,1")]
    public int MaxPitsPerRoom { get; set; } = 2;

    [Export] public PackedScene ChasingEnemyScene { get; set; }
    [Export] public PackedScene RangedEnemyScene { get; set; }
    [Export] public PackedScene JumpingEnemyScene { get; set; }
    [Export] public PackedScene BarrierScene { get; set; }

    [Export] public int MinimumEnemies = 2;
    [Export] public int MaximumEnemies = 7;
    [Export] public float FloorCellsPerEnemy = 40f;
    [Export] public float SpawnDistanceFromPlayer = 200f;
    [Export] public float EnemySpawnSpacing = 96f;

    [ExportGroup("TileMap Layers")]
    [Export] public TileMapLayer FloorLayer { get; set; }
    [Export] public TileMapLayer WallLayer { get; set; }
    [Export] public TileMapLayer WallTopLayer { get; set; }
    [Export] public TileMapLayer ObstacleLayer { get; set; }

    [ExportGroup("Floor Atlas Coords")]
    [Export] public int TileSourceId { get; set; } = 0;

    [Export(PropertyHint.Range, "0,1,0.05")]
    public float LargeFloorChance { get; set; } = 0.45f;

    [Export] public Vector2I LargeFloorStartCoords { get; set; } = new(4, 0);
    [Export] public Vector2I LargeFloorGridSize { get; set; } = new(3, 1);

    [Export] public Vector2I SmallFloorStartCoords { get; set; } = new(0, 0);
    [Export] public Vector2I SmallFloorGridSize { get; set; } = new(4, 2);

    [ExportGroup("Wall Atlas Coords")]
    [Export] public Vector2I NorthWallFaceCoords { get; set; } = new(8, 5);
    [Export] public Vector2I WallTopCoords { get; set; } = new(8, 4);
    [Export] public Vector2I LeftSideWallCoords { get; set; } = new(6, 7);
    [Export] public Vector2I RightSideWallCoords { get; set; } = new(10, 7);
    [Export] public Vector2I SouthWallCoords { get; set; } = new(8, 9);

    [ExportGroup("Corner Atlas Coords")]
    [Export] public Vector2I TopLeftCornerCoords { get; set; } = new(7, 4);
    [Export] public Vector2I TopRightCornerCoords { get; set; } = new(9, 4);
    [Export] public Vector2I BottomLeftWallFaceCoords { get; set; } = new(6, 9);
    [Export] public Vector2I BottomRightWallFaceCoords { get; set; } = new(10, 9);

    [ExportGroup("Obstacle / Pit Settings")]

    [Export]
    public Godot.Collections.Array<Vector2I> ObstacleAtlasCoords { get; set; } = new()
    {
        new(11, 1),
        new(11, 3),
        new(14, 0),
        new(14, 3),
        new(1, 5)
    };

    [Export]
    public Godot.Collections.Array<Vector2I> ObstacleCellSizes { get; set; } = new()
    {
        new(2, 1),
        new(3, 1),
        new(1, 2),
        new(1, 1),
        new(2, 2)
    };

    private readonly List<(Rect2I Rect, Vector2I AtlasCoords)> _placedObstacles = new();

    public IReadOnlyList<Rect2I> Rooms => _rooms;

    private const int CellSize = 64;
    private const int CorridorHalfWidth = 1;
    private const int RoomSpacingX = 26;
    private const int RoomSpacingY = 22;
    private const uint PitCollisionLayer = 4;

    private readonly HashSet<Vector2I> _floorCells = new();
    private readonly HashSet<Vector2I> _wallCells = new();
    private readonly HashSet<Vector2I> _pitCells = new();
    private readonly HashSet<Vector2I> _blockedDoorCells = new();
    private readonly HashSet<Vector2I> _occupiedPositions = new();

    private readonly List<Rect2I> _rooms = new();
    private readonly List<Rect2I> _pits = new();
    private readonly List<Encounter> _encounters = new();
    private readonly RandomNumberGenerator _random = new();

    private Player _player;
    private PackedScene[] _enemyScenes;
    private Encounter _activeEncounter;
    private bool _encountersEnabled;

    private static readonly Vector2I[] Directions =
    {
        Vector2I.Up,
        Vector2I.Left,
        Vector2I.Right
    };

    private sealed class Encounter
    {
        public int RoomIndex;
        public bool Started;
        public bool Cleared;
        public int RemainingEnemies;

        public readonly List<RoomBarrier> Barriers = new();
        public readonly List<Vector2I> DoorCells = new();
    }

    public override void _Ready()
    {
        if (!GodotObject.IsInstanceValid(PlayerNode))
        {
            GD.PushError("Assign Player Node on DungeonGenerator.");
            return;
        }

        _player = PlayerNode as Player;
        ZIndex = -10;

        if (GenerationSeed == 0)
        {
            _random.Randomize();
        }
        else
        {
            _random.Seed = (ulong)GenerationSeed;
        }

        CreateRooms();
        CreatePits();
        CreateWalls();
        BuildTileMap();
        CreatePitCollisions();
        PlacePlayer();

        _encountersEnabled = ValidateEncounterSetup();

        if (_encountersEnabled)
        {
            CreateEncounters();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_encountersEnabled ||
            _activeEncounter != null ||
            !GodotObject.IsInstanceValid(_player) ||
            !_player.IsPlayerMovable)
        {
            return;
        }

        Vector2 playerPosition = ToLocal(_player.GlobalPosition);

        foreach (Encounter encounter in _encounters)
        {
            if (encounter.Started)
            {
                continue;
            }

            Rect2 trigger = WorldRectangle(
                _rooms[encounter.RoomIndex]
            );

            if (!trigger.HasPoint(playerPosition))
            {
                continue;
            }

            encounter.Started = true;
            _activeEncounter = encounter;

            Callable.From(() => StartEncounter(encounter)).CallDeferred();
            break;
        }
    }

    private bool ValidateEncounterSetup()
    {
        if (!GodotObject.IsInstanceValid(_player) ||
            !GodotObject.IsInstanceValid(GameLoopNode))
        {
            GD.PushError(
                "DungeonGenerator: assign the Player and Game Loop nodes."
            );
            return false;
        }

        ChasingEnemyScene ??= GD.Load<PackedScene>(
            "res://scenes/enemies/chasing_enemy.tscn"
        );

        RangedEnemyScene ??= GD.Load<PackedScene>(
            "res://scenes/enemies/ranged_enemy.tscn"
        );

        JumpingEnemyScene ??= GD.Load<PackedScene>(
            "res://scenes/enemies/jumping_enemy.tscn"
        );

        BarrierScene ??= GD.Load<PackedScene>(
            "res://scenes/world/room_barrier.tscn"
        );

        _enemyScenes = new[]
        {
            ChasingEnemyScene,
            RangedEnemyScene,
            JumpingEnemyScene
        };

        for (int i = 0; i < _enemyScenes.Length; i++)
        {
            PackedScene scene = _enemyScenes[i];

            if (scene == null)
            {
                GD.PushError("DungeonGenerator: an enemy scene is missing.");
                return false;
            }

            Node probe = scene.Instantiate();

            bool correctType =
                (i == 0 && probe is Enemy) ||
                (i == 1 && probe is RangedEnemy) ||
                (i == 2 && probe is JumpingEnemy);

            bool valid = correctType &&
                probe.GetNodeOrNull<EnemyHealth>("EnemyHealth") != null &&
                probe.GetNodeOrNull<CatchDrop>("CatchDrop") != null;

            probe.Free();

            if (!valid)
            {
                GD.PushError(
                    $"{scene.ResourcePath}: check the root script, " +
                    "EnemyHealth child, and CatchDrop child."
                );
                return false;
            }
        }

        if (BarrierScene == null)
        {
            GD.PushError("DungeonGenerator: the barrier scene is missing.");
            return false;
        }

        Node barrierProbe = BarrierScene.Instantiate();
        bool validBarrier = barrierProbe is RoomBarrier;
        barrierProbe.Free();

        if (!validBarrier)
        {
            GD.PushError(
                "DungeonGenerator: attach RoomBarrier.cs to the barrier root."
            );
        }

        return validBarrier;
    }

    private void CreateRooms()
    {
        Vector2I gridPosition = Vector2I.Zero;
        int count = Mathf.Clamp(RoomCount, 1, 20);

        _occupiedPositions.Add(gridPosition);
        CreateRoom(gridPosition);

        for (int i = 1; i < count; i++)
        {
            List<Vector2I> available = new();

            foreach (Vector2I direction in Directions)
            {
                Vector2I candidate = gridPosition + direction;

                if (!_occupiedPositions.Contains(candidate))
                {
                    available.Add(candidate);
                }
            }

            if (available.Count == 0)
            {
                break;
            }

            Vector2I next = available[
                _random.RandiRange(0, available.Count - 1)
            ];

            _occupiedPositions.Add(next);
            CreateRoom(next);
            ConnectRooms(GridToCell(gridPosition), GridToCell(next));
            gridPosition = next;
        }
    }

    private void CreateRoom(Vector2I gridPosition)
    {
        Vector2I center = GridToCell(gridPosition);
        int width = _random.RandiRange(12, 18);
        int height = _random.RandiRange(9, 13);

        Rect2I room = new(
            new Vector2I(center.X - width / 2, center.Y - height / 2),
            new Vector2I(width, height)
        );

        _rooms.Add(room);

        for (int y = room.Position.Y; y < room.End.Y; y++)
        {
            for (int x = room.Position.X; x < room.End.X; x++)
            {
                _floorCells.Add(new Vector2I(x, y));
            }
        }
    }

    private static Vector2I GridToCell(Vector2I position)
    {
        return new Vector2I(
            position.X * RoomSpacingX,
            position.Y * RoomSpacingY
        );
    }

    private void ConnectRooms(Vector2I start, Vector2I end)
    {
        if (start.X == end.X)
        {
            for (int y = Mathf.Min(start.Y, end.Y);
                y <= Mathf.Max(start.Y, end.Y);
                y++)
            {
                for (int offset = -CorridorHalfWidth;
                    offset <= CorridorHalfWidth;
                    offset++)
                {
                    _floorCells.Add(new Vector2I(start.X + offset, y));
                }
            }
        }
        else
        {
            for (int x = Mathf.Min(start.X, end.X);
                x <= Mathf.Max(start.X, end.X);
                x++)
            {
                for (int offset = -CorridorHalfWidth;
                    offset <= CorridorHalfWidth;
                    offset++)
                {
                    _floorCells.Add(new Vector2I(x, start.Y + offset));
                }
            }
        }
    }

    private void CreatePits()
    {
        _placedObstacles.Clear();

        int obstacleCount = Mathf.Min(
            ObstacleAtlasCoords?.Count ?? 0,
            ObstacleCellSizes?.Count ?? 0
        );

        if (!EnablePits || obstacleCount == 0)
        {
            return;
        }

        for (int i = 1; i < _rooms.Count - 1; i++)
        {
            if (_random.Randf() >= Mathf.Clamp(PitRoomChance, 0f, 1f))
            {
                continue;
            }

            Rect2I room = _rooms[i];
            int count = _random.RandiRange(
                1,
                Mathf.Clamp(MaxPitsPerRoom, 1, 4)
            );

            for (int pitIndex = 0; pitIndex < count; pitIndex++)
            {
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    int obstacleIndex = _random.RandiRange(0, obstacleCount - 1);
                    Vector2I size = ObstacleCellSizes[obstacleIndex];
                    Vector2I chosenAtlas = ObstacleAtlasCoords[obstacleIndex];

                    int width = size.X;
                    int height = size.Y;

                    int minimumX = room.Position.X + 2;
                    int minimumY = room.Position.Y + 2;
                    int maximumX = room.End.X - 2 - width;
                    int maximumY = room.End.Y - 2 - height;

                    if (maximumX < minimumX || maximumY < minimumY)
                    {
                        continue;
                    }

                    Rect2I candidate = new(
                        new Vector2I(
                            _random.RandiRange(minimumX, maximumX),
                            _random.RandiRange(minimumY, maximumY)
                        ),
                        new Vector2I(width, height)
                    );

                    if (!CanPlacePit(room, candidate))
                    {
                        continue;
                    }

                    _pits.Add(candidate);
                    _placedObstacles.Add((candidate, chosenAtlas));

                    for (int y = candidate.Position.Y; y < candidate.End.Y; y++)
                    {
                        for (int x = candidate.Position.X;
                            x < candidate.End.X;
                            x++)
                        {
                            _pitCells.Add(new Vector2I(x, y));
                        }
                    }

                    break;
                }
            }
        }
    }

    private bool CanPlacePit(Rect2I room, Rect2I candidate)
    {
        Vector2I center = RoomCenterCell(room);

        for (int y = candidate.Position.Y; y < candidate.End.Y; y++)
        {
            for (int x = candidate.Position.X; x < candidate.End.X; x++)
            {
                if (Mathf.Abs(x - center.X) <= CorridorHalfWidth ||
                    Mathf.Abs(y - center.Y) <= CorridorHalfWidth)
                {
                    return false;
                }
            }
        }

        for (int y = candidate.Position.Y - 2; y < candidate.End.Y + 2; y++)
        {
            for (int x = candidate.Position.X - 2; x < candidate.End.X + 2; x++)
            {
                if (_pitCells.Contains(new Vector2I(x, y)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void CreateWalls()
    {
        foreach (Vector2I floor in _floorCells)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Vector2I neighbor = floor + new Vector2I(x, y);

                    if (!_floorCells.Contains(neighbor))
                    {
                        _wallCells.Add(neighbor);
                    }
                }
            }
        }
    }

    private void CreatePitCollisions()
    {
        StaticBody2D pits = new()
        {
            Name = "Pits",
            CollisionLayer = PitCollisionLayer,
            CollisionMask = 0
        };

        foreach (Rect2I pit in _pits)
        {
            pits.AddChild(new CollisionShape2D
            {
                Shape = new RectangleShape2D
                {
                    Size = new Vector2(
                        pit.Size.X * CellSize,
                        pit.Size.Y * CellSize
                    )
                },
                Position = RoomCenter(pit)
            });
        }

        AddChild(pits);
    }

    private void PlacePlayer()
    {
        PlayerNode.GlobalPosition = GetRoomWorldCenter(0);

        if (PlayerNode is CharacterBody2D body)
        {
            body.Velocity = Vector2.Zero;
            body.SetCollisionMaskValue(3, true);
        }
    }

    private void CreateEncounters()
    {
        for (int i = 1; i < _rooms.Count - 1; i++)
        {
            Encounter encounter = new()
            {
                RoomIndex = i
            };

            CreateDoor(encounter, i - 1);
            CreateDoor(encounter, i + 1);
            _encounters.Add(encounter);
        }
    }

    private void CreateDoor(Encounter encounter, int neighboringRoom)
    {
        Rect2I room = _rooms[encounter.RoomIndex];
        Vector2I center = RoomCenterCell(room);
        Vector2I neighbor = RoomCenterCell(_rooms[neighboringRoom]);

        Vector2 position;
        bool horizontal;

        if (neighbor.X != center.X)
        {
            bool left = neighbor.X < center.X;
            int edgeX = left ? room.Position.X : room.End.X;
            int outsideX = left ? edgeX - 1 : edgeX;

            position = new Vector2(
                edgeX * CellSize + (left ? -CellSize : CellSize),
                (center.Y + 0.5f) * CellSize
            );

            horizontal = false;

            for (int offset = -CorridorHalfWidth;
                offset <= CorridorHalfWidth;
                offset++)
            {
                encounter.DoorCells.Add(
                    new Vector2I(outsideX, center.Y + offset)
                );
            }
        }
        else
        {
            bool above = neighbor.Y < center.Y;
            int edgeY = above ? room.Position.Y : room.End.Y;
            int outsideY = above ? edgeY - 1 : edgeY;

            position = new Vector2(
                (center.X + 0.5f) * CellSize,
                edgeY * CellSize + (above ? -CellSize : CellSize)
            );

            horizontal = true;

            for (int offset = -CorridorHalfWidth;
                offset <= CorridorHalfWidth;
                offset++)
            {
                encounter.DoorCells.Add(
                    new Vector2I(center.X + offset, outsideY)
                );
            }
        }

        RoomBarrier barrier = BarrierScene.Instantiate<RoomBarrier>();
        barrier.StartsLocked = false;
        barrier.BarrierSize = new Vector2(
            (CorridorHalfWidth * 2 + 1) * CellSize,
            24f
        );
        barrier.Position = position;
        barrier.Rotation = horizontal ? 0f : Mathf.Pi * 0.5f;

        AddChild(barrier);
        encounter.Barriers.Add(barrier);
    }

    private void StartEncounter(Encounter encounter)
    {
        if (!IsInsideTree() ||
            !GodotObject.IsInstanceValid(_player) ||
            !_player.IsPlayerMovable)
        {
            encounter.Started = false;
            _activeEncounter = null;
            return;
        }

        Rect2I room = _rooms[encounter.RoomIndex];
        int floorCount = CountUsableFloor(room);
        int minimum = Mathf.Clamp(MinimumEnemies, 1, 20);
        int maximum = Mathf.Clamp(MaximumEnemies, minimum, 20);

        int desiredCount = Mathf.Clamp(
            Mathf.CeilToInt(floorCount / Mathf.Max(1f, FloorCellsPerEnemy)) +
            (encounter.RoomIndex - 1) / 3,
            minimum,
            maximum
        );

        List<Vector2I> positions = GetSpawnCells(room, desiredCount);

        if (positions.Count == 0)
        {
            GD.PushError(
                $"Room {encounter.RoomIndex + 1}: no safe enemy spawn positions."
            );

            _encountersEnabled = false;
            _activeEncounter = null;
            return;
        }

        encounter.RemainingEnemies = positions.Count;
        SetRoomLocked(encounter, true);

        int firstType = _random.RandiRange(0, _enemyScenes.Length - 1);

        for (int i = 0; i < positions.Count; i++)
        {
            PackedScene scene = _enemyScenes[
                (firstType + i) % _enemyScenes.Length
            ];

            CharacterBody2D enemy = scene.Instantiate<CharacterBody2D>();
            ConfigureEnemy(enemy);

            enemy.Position = GameLoopNode.ToLocal(
                ToGlobal(CellCenter(positions[i]))
            );

            EnemyHealth health = enemy.GetNode<EnemyHealth>("EnemyHealth");
            CatchDrop drop = enemy.GetNode<CatchDrop>("CatchDrop");

            drop.HealthNode = health;
            drop.EnemyNode = enemy;
            drop.DropContainer = GameLoopNode;
            drop.DungeonNode = this;

            health.Died += () => OnEnemyDied(encounter);

            GameLoopNode.AddChild(enemy);
        }

        GD.Print(
            $"Room {encounter.RoomIndex + 1}: " +
            $"{encounter.RemainingEnemies} enemies. Doors locked."
        );
    }

    private void ConfigureEnemy(CharacterBody2D enemy)
    {
        switch (enemy)
        {
            case Enemy chaser:
                chaser.PlayerNode = _player;
                chaser.GameLoopNode = GameLoopNode;
                chaser.DungeonNode = this;
                break;

            case RangedEnemy ranged:
                ranged.PlayerNode = _player;
                ranged.GameLoopNode = GameLoopNode;
                ranged.DungeonNode = this;
                break;

            case JumpingEnemy jumper:
                jumper.PlayerNode = _player;
                jumper.GameLoopNode = GameLoopNode;
                jumper.DungeonNode = this;
                break;
        }
    }

    private int CountUsableFloor(Rect2I room)
    {
        int count = 0;

        for (int y = room.Position.Y; y < room.End.Y; y++)
        {
            for (int x = room.Position.X; x < room.End.X; x++)
            {
                if (IsWalkableCell(new Vector2I(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private List<Vector2I> GetSpawnCells(Rect2I room, int desiredCount)
    {
        List<Vector2I> candidates = new();

        for (int y = room.Position.Y + 1; y < room.End.Y - 1; y++)
        {
            for (int x = room.Position.X + 1; x < room.End.X - 1; x++)
            {
                Vector2I cell = new(x, y);

                if (!IsWalkableCell(cell))
                {
                    continue;
                }

                Vector2 position = ToGlobal(CellCenter(cell));

                if (position.DistanceTo(_player.GlobalPosition) <
                    Mathf.Max(64f, SpawnDistanceFromPlayer))
                {
                    continue;
                }

                candidates.Add(cell);
            }
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int other = _random.RandiRange(0, i);
            Vector2I temporary = candidates[i];
            candidates[i] = candidates[other];
            candidates[other] = temporary;
        }

        List<Vector2I> selected = new();

        foreach (Vector2I candidate in candidates)
        {
            Vector2 position = ToGlobal(CellCenter(candidate));
            bool enoughSpace = true;

            foreach (Vector2I existing in selected)
            {
                Vector2 existingPosition = ToGlobal(CellCenter(existing));

                if (position.DistanceTo(existingPosition) <
                    Mathf.Max(64f, EnemySpawnSpacing))
                {
                    enoughSpace = false;
                    break;
                }
            }

            if (!enoughSpace)
            {
                continue;
            }

            selected.Add(candidate);

            if (selected.Count >= desiredCount)
            {
                break;
            }
        }

        return selected;
    }

    private void OnEnemyDied(Encounter encounter)
    {
        if (encounter.Cleared || encounter.RemainingEnemies <= 0)
        {
            return;
        }

        encounter.RemainingEnemies--;

        if (encounter.RemainingEnemies == 0)
        {
            encounter.Cleared = true;

            Callable.From(() =>
            {
                if (!IsInsideTree())
                {
                    return;
                }

                SetRoomLocked(encounter, false);
                _activeEncounter = null;

                GD.Print($"Room {encounter.RoomIndex + 1} cleared.");
            }).CallDeferred();
        }
    }

    private void SetRoomLocked(Encounter encounter, bool locked)
    {
        foreach (Vector2I cell in encounter.DoorCells)
        {
            if (locked)
            {
                _blockedDoorCells.Add(cell);
            }
            else
            {
                _blockedDoorCells.Remove(cell);
            }
        }

        foreach (RoomBarrier barrier in encounter.Barriers)
        {
            barrier.SetLocked(locked);
        }
    }

    public bool IsWalkableCell(Vector2I cell)
    {
        return _floorCells.Contains(cell) &&
            !_pitCells.Contains(cell) &&
            !_blockedDoorCells.Contains(cell);
    }

    public Vector2 GetRoomWorldCenter(int index)
    {
        return ToGlobal(RoomCenter(_rooms[index]));
    }

    private static Vector2I RoomCenterCell(Rect2I room)
    {
        return new Vector2I(
            room.Position.X + room.Size.X / 2,
            room.Position.Y + room.Size.Y / 2
        );
    }

    private static Vector2 RoomCenter(Rect2I room)
    {
        return new Vector2(
            (room.Position.X + room.Size.X / 2f) * CellSize,
            (room.Position.Y + room.Size.Y / 2f) * CellSize
        );
    }

    private static Vector2 CellCenter(Vector2I cell)
    {
        return new Vector2(
            (cell.X + 0.5f) * CellSize,
            (cell.Y + 0.5f) * CellSize
        );
    }

    private static Rect2 WorldRectangle(Rect2I rectangle)
    {
        return new Rect2(
            new Vector2(
                rectangle.Position.X * CellSize,
                rectangle.Position.Y * CellSize
            ),
            new Vector2(
                rectangle.Size.X * CellSize,
                rectangle.Size.Y * CellSize
            )
        );
    }

    private void BuildTileMap()
    {
        PaintFloors();
        PaintWalls();
        PaintObstacles();
    }

    private void PaintFloors()
    {
        if (FloorLayer == null)
        {
            return;
        }
        FloorLayer.Clear();

        HashSet<Vector2I> coveredByLarge = new();


        foreach (Vector2I originCell in _floorCells)
        {
            if (originCell.X % 2 != 0 || originCell.Y % 2 != 0)
            {
                continue;
            }

            Vector2I right = originCell + Vector2I.Right;
            Vector2I down = originCell + Vector2I.Down;
            Vector2I diag = originCell + Vector2I.One;

            bool fits2x2 = _floorCells.Contains(right) &&
                           _floorCells.Contains(down) &&
                           _floorCells.Contains(diag);

            if (fits2x2 && _random.Randf() < LargeFloorChance)
            {
                FloorLayer.SetCell(originCell, TileSourceId, GetRandomLargeFloor());

                coveredByLarge.Add(originCell);
                coveredByLarge.Add(right);
                coveredByLarge.Add(down);
                coveredByLarge.Add(diag);
            }
        }

        foreach (Vector2I floorCell in _floorCells)
        {
            if (!coveredByLarge.Contains(floorCell))
            {
                FloorLayer.SetCell(floorCell, TileSourceId, GetRandomSmallFloor());
            }
        }
    }

    private void PaintWalls()
    {
        if (WallLayer == null)
        {
            return;
        }
        WallLayer.Clear();
        WallTopLayer?.Clear();

        foreach (Vector2I cell in _wallCells)
        {
            bool floorS = _floorCells.Contains(cell + Vector2I.Down);
            bool floorN = _floorCells.Contains(cell + Vector2I.Up);
            bool floorW = _floorCells.Contains(cell + Vector2I.Left);
            bool floorE = _floorCells.Contains(cell + Vector2I.Right);

            bool floorNW = _floorCells.Contains(cell + new Vector2I(-1, -1));
            bool floorNE = _floorCells.Contains(cell + new Vector2I(1, -1));
            bool floorSW = _floorCells.Contains(cell + new Vector2I(-1, 1));
            bool floorSE = _floorCells.Contains(cell + new Vector2I(1, 1));

            if (floorS)
            {
                WallLayer.SetCell(cell, TileSourceId, NorthWallFaceCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, WallTopCoords);
            }
            else if (floorN && floorE && !floorW)
            {
                WallLayer.SetCell(cell, TileSourceId, SouthWallCoords);
                WallTopLayer?.SetCell(cell, TileSourceId, LeftSideWallCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, WallTopCoords);
            }
            else if (floorN && floorW && !floorE)
            {
                WallLayer.SetCell(cell, TileSourceId, SouthWallCoords);
                WallTopLayer?.SetCell(cell, TileSourceId, RightSideWallCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, WallTopCoords);
            }
            else if (floorN && !floorW && !floorE)
            {
                WallLayer.SetCell(cell, TileSourceId, SouthWallCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, WallTopCoords);
            }
            else if (floorE && !floorW)
            {
                WallLayer.SetCell(cell, TileSourceId, LeftSideWallCoords);
            }
            else if (floorW && !floorE)
            {
                WallLayer.SetCell(cell, TileSourceId, RightSideWallCoords);
            }
            else if (floorSE)
            {
                WallLayer.SetCell(cell, TileSourceId, LeftSideWallCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, TopLeftCornerCoords);
            }
            else if (floorSW)
            {
                WallLayer.SetCell(cell, TileSourceId, RightSideWallCoords);
                WallTopLayer?.SetCell(cell + Vector2I.Up, TileSourceId, TopRightCornerCoords);
            }
            else if (floorNE)
            {
                WallLayer.SetCell(cell, TileSourceId, BottomLeftWallFaceCoords);
            }
            else if (floorNW)
            {
                WallLayer.SetCell(cell, TileSourceId, BottomRightWallFaceCoords);
            }
        }
    }

    private Vector2I GetRandomLargeFloor()
    {
        int maxX = Mathf.Max(1, LargeFloorGridSize.X) - 1;
        int maxY = Mathf.Max(1, LargeFloorGridSize.Y) - 1;

        int offsetX = _random.RandiRange(0, maxX) * 2;
        int offsetY = _random.RandiRange(0, maxY) * 2;

        return LargeFloorStartCoords + new Vector2I(offsetX, offsetY);
    }

    private Vector2I GetRandomSmallFloor()
    {
        int maxX = Mathf.Max(1, SmallFloorGridSize.X) - 1;
        int maxY = Mathf.Max(1, SmallFloorGridSize.Y) - 1;

        int offsetX = _random.RandiRange(0, maxX);
        int offsetY = _random.RandiRange(0, maxY);

        return SmallFloorStartCoords + new Vector2I(offsetX, offsetY);
    }

    private void PaintObstacles()
    {
        if (ObstacleLayer == null)
        {
            return;
        }
        ObstacleLayer.Clear();

        foreach ((Rect2I rect, Vector2I atlasCoords) in _placedObstacles)
        {
            ObstacleLayer.SetCell(rect.Position, TileSourceId, atlasCoords);
        }
    }
}
