using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Generation;

public partial class DungeonGenerator : Node2D
{
	[Export]
	public Node2D PlayerNode { get; set; }

	[Export(PropertyHint.Range, "1,20,1")]
	public int RoomCount { get; set; } = 6;

	[Export]
	public int GenerationSeed { get; set; } = 0;

	private const int CellSize = 64;
	private const int CorridorHalfWidth = 1;
	private const int RoomSpacingX = 26;
	private const int RoomSpacingY = 22;

	private readonly HashSet<Vector2I> _floorCells = new();
	private readonly HashSet<Vector2I> _wallCells = new();
	private readonly HashSet<Vector2I> _occupiedPositions = new();
	private readonly List<Rect2I> _rooms = new();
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
		CreateWalls();
		PlacePlayer();
		QueueRedraw();

		GD.Print($"Generated {_rooms.Count} connected rooms.");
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
				availablePositions.Count - 1);

			Vector2I nextPosition = availablePositions[selectedIndex];

			_occupiedPositions.Add(nextPosition);
			CreateRoom(nextPosition);

			ConnectRooms(
				GridToCell(gridPosition),
				GridToCell(nextPosition));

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
				center.Y - height / 2),
			new Vector2I(width, height));

		_rooms.Add(room);

		for (int y = room.Position.Y; y < room.End.Y; y++)
		{
			for (int x = room.Position.X; x < room.End.X; x++)
			{
				_floorCells.Add(new Vector2I(x, y));
			}
		}
	}

	private static Vector2I GridToCell(Vector2I gridPosition)
	{
		return new Vector2I(
			gridPosition.X * RoomSpacingX,
			gridPosition.Y * RoomSpacingY);
	}

	private void ConnectRooms(Vector2I start, Vector2I end)
	{
		if (start.X == end.X)
		{
			CarveVerticalCorridor(start.X, start.Y, end.Y);
		}
		else
		{
			CarveHorizontalCorridor(start.Y, start.X, end.X);
		}
	}

	private void CarveVerticalCorridor(int x, int startY, int endY)
	{
		int minimumY = Mathf.Min(startY, endY);
		int maximumY = Mathf.Max(startY, endY);

		for (int y = minimumY; y <= maximumY; y++)
		{
			for (int offset = -CorridorHalfWidth;
				 offset <= CorridorHalfWidth; offset++)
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
				 offset <= CorridorHalfWidth; offset++)
			{
				_floorCells.Add(new Vector2I(x, y + offset));
			}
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
			CollisionShape2D collision = new()
			{
				Shape = shape,
				Position = CellCenter(cell)
			};

			walls.AddChild(collision);
		}
	}

	private void PlacePlayer()
	{
		PlayerNode.GlobalPosition = ToGlobal(RoomCenter(_rooms[0]));

		if (PlayerNode is CharacterBody2D body)
			body.Velocity = Vector2.Zero;
	}

	private static Vector2 RoomCenter(Rect2I room)
	{
		return new Vector2(
			(room.Position.X + room.Size.X / 2.0f) * CellSize,
			(room.Position.Y + room.Size.Y / 2.0f) * CellSize);
	}

	private static Vector2 CellCenter(Vector2I cell)
	{
		return new Vector2(
			(cell.X + 0.5f) * CellSize,
			(cell.Y + 0.5f) * CellSize);
	}

	private static Rect2 CellRectangle(Vector2I cell)
	{
		return new Rect2(
			new Vector2(cell.X * CellSize, cell.Y * CellSize),
			new Vector2(CellSize, CellSize));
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
		{
			DrawRect(CellRectangle(cell), wallColor);
		}

		if (_rooms.Count > 0)
		{
			DrawCircle(
				RoomCenter(_rooms[0]),
				24.0f,
				new Color("#73C8EF"));

			DrawCircle(
				RoomCenter(_rooms[_rooms.Count - 1]),
				24.0f,
				new Color("#E6BD69"));
		}
	}
}
