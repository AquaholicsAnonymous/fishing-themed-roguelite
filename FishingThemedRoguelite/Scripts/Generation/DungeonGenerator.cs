using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Generation;

public partial class DungeonGenerator : Node2D
{
	[Export] public Node2D PlayerNode { get; set; }

	[Export(PropertyHint.Range, "1,20,1")]
	public int RoomCount { get; set; } = 6;

	[Export] public int GenerationSeed { get; set; } = 0;

	[Export] public bool EnablePits { get; set; } = true;

	[Export(PropertyHint.Range, "0,1,0.05")]
	public float PitRoomChance { get; set; } = 0.8f;

	[Export(PropertyHint.Range, "1,4,1")]
	public int MaxPitsPerRoom { get; set; } = 2;

	private const int CellSize = 64;
	private const int CorridorHalfWidth = 1;
	private const int RoomSpacingX = 26;
	private const int RoomSpacingY = 22;

	// Godot collision layer 3, represented as a bitmask.
	private const uint PitCollisionLayer = 4;

	private readonly HashSet<Vector2I> _floorCells = new();
	private readonly HashSet<Vector2I> _wallCells = new();
	private readonly HashSet<Vector2I> _pitCells = new();
	private readonly HashSet<Vector2I> _occupiedPositions = new();

	private readonly List<Rect2I> _rooms = new();
	private readonly List<Rect2I> _pits = new();

	private readonly RandomNumberGenerator _random = new();

	private static readonly Vector2I[] Directions =
	{
		Vector2I.Up,
		Vector2I.Left,
		Vector2I.Right
	};

	public override void _Ready()
	{
		if (PlayerNode == null)
		{
			GD.PushError("Assign Player Node on DungeonGenerator.");
			return;
		}

		ZIndex = -10;

		if (GenerationSeed == 0)
			_random.Randomize();
		else
			_random.Seed = (ulong)GenerationSeed;

		CreateRooms();
		CreatePits();
		CreateWalls();
		CreatePitCollisions();
		PlacePlayer();

		QueueRedraw();

		GD.Print(
			$"Generated {_rooms.Count} connected rooms and {_pits.Count} pits."
		);
	}

	private void CreateRooms()
	{
		Vector2I gridPosition = Vector2I.Zero;
		int count = Mathf.Clamp(RoomCount, 1, 20);

		_occupiedPositions.Add(gridPosition);
		CreateRoom(gridPosition);

		for (int i = 1; i < count; i++)
		{
			List<Vector2I> availablePositions = new();

			foreach (Vector2I direction in Directions)
			{
				Vector2I candidate = gridPosition + direction;

				if (!_occupiedPositions.Contains(candidate))
					availablePositions.Add(candidate);
			}

			if (availablePositions.Count == 0)
			{
				GD.PushError("No available position for the next room.");
				break;
			}

			int selectedIndex = _random.RandiRange(
				0,
				availablePositions.Count - 1
			);

			Vector2I nextPosition = availablePositions[selectedIndex];

			_occupiedPositions.Add(nextPosition);
			CreateRoom(nextPosition);

			ConnectRooms(
				GridToCell(gridPosition),
				GridToCell(nextPosition)
			);

			gridPosition = nextPosition;
		}
	}

	private void CreateRoom(Vector2I gridPosition)
	{
		Vector2I center = GridToCell(gridPosition);

		int width = _random.RandiRange(12, 18);
		int height = _random.RandiRange(9, 13);

		Rect2I room = new(
			new Vector2I(
				center.X - width / 2,
				center.Y - height / 2
			),
			new Vector2I(width, height)
		);

		_rooms.Add(room);

		for (int y = room.Position.Y; y < room.End.Y; y++)
		{
			for (int x = room.Position.X; x < room.End.X; x++)
				_floorCells.Add(new Vector2I(x, y));
		}
	}

	private static Vector2I GridToCell(Vector2I gridPosition)
	{
		return new Vector2I(
			gridPosition.X * RoomSpacingX,
			gridPosition.Y * RoomSpacingY
		);
	}

	private void ConnectRooms(Vector2I start, Vector2I end)
	{
		if (start.X == end.X)
			CarveVerticalCorridor(start.X, start.Y, end.Y);
		else
			CarveHorizontalCorridor(start.Y, start.X, end.X);
	}

	private void CarveVerticalCorridor(int x, int startY, int endY)
	{
		int minimumY = Mathf.Min(startY, endY);
		int maximumY = Mathf.Max(startY, endY);

		for (int y = minimumY; y <= maximumY; y++)
		{
			for (int offset = -CorridorHalfWidth;
				 offset <= CorridorHalfWidth;
				 offset++)
			{
				_floorCells.Add(new Vector2I(x + offset, y));
			}
		}
	}

	private void CarveHorizontalCorridor(int y, int startX, int endX)
	{
		int minimumX = Mathf.Min(startX, endX);
		int maximumX = Mathf.Max(startX, endX);

		for (int x = minimumX; x <= maximumX; x++)
		{
			for (int offset = -CorridorHalfWidth;
				 offset <= CorridorHalfWidth;
				 offset++)
			{
				_floorCells.Add(new Vector2I(x, y + offset));
			}
		}
	}

	private void CreatePits()
	{
		if (!EnablePits)
			return;

		// Keep the starting room and final boss room clear.
		for (int i = 1; i < _rooms.Count - 1; i++)
		{
			if (_random.Randf() >= Mathf.Clamp(PitRoomChance, 0f, 1f))
				continue;

			Rect2I room = _rooms[i];

			int desiredCount = _random.RandiRange(
				1,
				Mathf.Clamp(MaxPitsPerRoom, 1, 4)
			);

			for (int pitIndex = 0; pitIndex < desiredCount; pitIndex++)
			{
				for (int attempt = 0; attempt < 40; attempt++)
				{
					int width = _random.RandiRange(1, 3);
					int height = _random.RandiRange(1, 3);

					int minimumX = room.Position.X + 2;
					int minimumY = room.Position.Y + 2;

					int maximumX = room.End.X - 2 - width;
					int maximumY = room.End.Y - 2 - height;

					if (maximumX < minimumX || maximumY < minimumY)
						continue;

					Rect2I candidate = new(
						new Vector2I(
							_random.RandiRange(minimumX, maximumX),
							_random.RandiRange(minimumY, maximumY)
						),
						new Vector2I(width, height)
					);

					if (!CanPlacePit(room, candidate))
						continue;

					AddPit(candidate);
					break;
				}
			}
		}
	}

	private bool CanPlacePit(Rect2I room, Rect2I candidate)
	{
		int centerX = room.Position.X + room.Size.X / 2;
		int centerY = room.Position.Y + room.Size.Y / 2;

		for (int y = candidate.Position.Y; y < candidate.End.Y; y++)
		{
			for (int x = candidate.Position.X; x < candidate.End.X; x++)
			{
				// Preserve a three-cell-wide cross through the room.
				// These routes connect the central doorway positions.
				if (Mathf.Abs(x - centerX) <= CorridorHalfWidth ||
					Mathf.Abs(y - centerY) <= CorridorHalfWidth)
				{
					return false;
				}
			}
		}

		// Leave at least two floor cells between separate pits.
		for (int y = candidate.Position.Y - 2;
			 y < candidate.End.Y + 2;
			 y++)
		{
			for (int x = candidate.Position.X - 2;
				 x < candidate.End.X + 2;
				 x++)
			{
				if (_pitCells.Contains(new Vector2I(x, y)))
					return false;
			}
		}

		return true;
	}

	private void AddPit(Rect2I pit)
	{
		_pits.Add(pit);

		for (int y = pit.Position.Y; y < pit.End.Y; y++)
		{
			for (int x = pit.Position.X; x < pit.End.X; x++)
				_pitCells.Add(new Vector2I(x, y));
		}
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
						_wallCells.Add(neighbor);
				}
			}
		}

		StaticBody2D walls = new()
		{
			Name = "Walls",
			CollisionLayer = 1,
			CollisionMask = 0
		};

		AddChild(walls);

		RectangleShape2D shape = new()
		{
			Size = new Vector2(CellSize, CellSize)
		};

		foreach (Vector2I cell in _wallCells)
		{
			walls.AddChild(new CollisionShape2D
			{
				Shape = shape,
				Position = CellCenter(cell)
			});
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

		AddChild(pits);

		foreach (Rect2I pit in _pits)
		{
			RectangleShape2D shape = new()
			{
				Size = new Vector2(
					pit.Size.X * CellSize,
					pit.Size.Y * CellSize
				)
			};

			pits.AddChild(new CollisionShape2D
			{
				Shape = shape,
				Position = RoomCenter(pit)
			});
		}
	}

	private void PlacePlayer()
	{
		PlayerNode.GlobalPosition = ToGlobal(RoomCenter(_rooms[0]));

		if (PlayerNode is CharacterBody2D body)
		{
			body.Velocity = Vector2.Zero;

			// Preserve existing collision settings and enable pit detection.
			body.SetCollisionMaskValue(3, true);
		}
	}

	public bool IsWalkableCell(Vector2I cell)
	{
		return _floorCells.Contains(cell) &&
			!_pitCells.Contains(cell);
	}

	private static Vector2 RoomCenter(Rect2I room)
	{
		return new Vector2(
			(room.Position.X + room.Size.X / 2.0f) * CellSize,
			(room.Position.Y + room.Size.Y / 2.0f) * CellSize
		);
	}

	private static Vector2 CellCenter(Vector2I cell)
	{
		return new Vector2(
			(cell.X + 0.5f) * CellSize,
			(cell.Y + 0.5f) * CellSize
		);
	}

	private static Rect2 CellRectangle(Vector2I cell)
	{
		return new Rect2(
			new Vector2(cell.X * CellSize, cell.Y * CellSize),
			new Vector2(CellSize, CellSize)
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

	public override void _Draw()
	{
		Color floorColor = new("#354D43");
		Color alternateFloorColor = new("#395247");
		Color wallColor = new("#172B26");

		foreach (Vector2I cell in _floorCells)
		{
			Color color = ((cell.X + cell.Y) & 1) == 0
				? floorColor
				: alternateFloorColor;

			DrawRect(CellRectangle(cell), color);
		}

		foreach (Vector2I cell in _wallCells)
			DrawRect(CellRectangle(cell), wallColor);

		foreach (Rect2I pit in _pits)
		{
			Rect2 rectangle = WorldRectangle(pit);

			DrawRect(rectangle, new Color("#070F16"));

			DrawRect(
				rectangle.Grow(-5f),
				new Color("#10212D")
			);

			DrawRect(
				rectangle,
				new Color("#63818A"),
				false,
				3f
			);
		}

		if (_rooms.Count > 0)
		{
			DrawCircle(
				RoomCenter(_rooms[0]),
				24f,
				new Color("#73C8EF")
			);

			DrawCircle(
				RoomCenter(_rooms[_rooms.Count - 1]),
				24f,
				new Color("#E6BD69")
			);
		}
	}
}
