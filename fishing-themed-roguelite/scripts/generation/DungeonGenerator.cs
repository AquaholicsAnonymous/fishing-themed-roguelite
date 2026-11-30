using Godot;
using System.Collections.Generic;

namespace FishingThemedRoguelite.Generation;

public partial class DungeonGenerator : Node2D
{
	[Export] public Node2D PlayerNode { get; set; }
	[Export(PropertyHint.Range, "1,20,1")]
	public int RoomCount { get; set; } = 6;
	[Export] public int GenerationSeed { get; set; } = 0;

	private const int CellSize = 64;
	private const int CorridorHalfWidth = 1;

	private readonly HashSet<Vector2I> _floorCells = new();
	private readonly HashSet<Vector2I> _wallCells = new();
	private readonly List<Rect2I> _rooms = new();
	private readonly RandomNumberGenerator _random = new();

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
		int previousTop = 0;

		for (int i = 0; i < Mathf.Clamp(RoomCount, 1, 20); i++)
		{
			int width = _random.RandiRange(12, 18);
			int height = _random.RandiRange(9, 13);
			int gap = _random.RandiRange(4, 7);
			int top = i == 0 ? 0 : previousTop - gap - height;

			Rect2I room = new(
				new Vector2I(-width / 2, top),
				new Vector2I(width, height));

			_rooms.Add(room);

			for (int y = room.Position.Y; y < room.End.Y; y++)
			{
				for (int x = room.Position.X; x < room.End.X; x++)
				{
					_floorCells.Add(new Vector2I(x, y));
				}
			}

			if (i > 0)
			{
				for (int y = room.End.Y; y < previousTop; y++)
				{
					for (int x = -CorridorHalfWidth;
						 x <= CorridorHalfWidth; x++)
					{
						_floorCells.Add(new Vector2I(x, y));
					}
				}
			}

			previousTop = top;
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
		Rect2I startRoom = _rooms[0];

		Vector2 spawn = new(
			(startRoom.Position.X + startRoom.Size.X / 2.0f) * CellSize,
			(startRoom.Position.Y + startRoom.Size.Y / 2.0f) * CellSize);

		PlayerNode.GlobalPosition = ToGlobal(spawn);

		if (PlayerNode is CharacterBody2D body)
			body.Velocity = Vector2.Zero;
	}

	private static Vector2 CellCenter(Vector2I cell)
	{
		return new Vector2(
			(cell.X + 0.5f) * CellSize,
			(cell.Y + 0.5f) * CellSize);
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
			Rect2I finalRoom = _rooms[_rooms.Count - 1];

			Vector2 marker = new(
				(finalRoom.Position.X + finalRoom.Size.X / 2.0f) * CellSize,
				(finalRoom.Position.Y + finalRoom.Size.Y / 2.0f) * CellSize);

			DrawCircle(marker, 24.0f, new Color("#E6BD69"));
		}
	}

	private static Rect2 CellRectangle(Vector2I cell)
	{
		return new Rect2(
			new Vector2(cell.X * CellSize, cell.Y * CellSize),
			new Vector2(CellSize, CellSize));
	}
}
