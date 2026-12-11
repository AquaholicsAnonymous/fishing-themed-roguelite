using Godot;

namespace FishingThemedRoguelite.Generation;

public partial class RoomBarrier : StaticBody2D
{
    [Export] public Vector2 BarrierSize = new(192f, 24f);
    [Export] public bool StartsLocked = true;

    public bool IsLocked { get; private set; }

    private CollisionShape2D _collisionShape;

    public override void _Ready()
    {
        CollisionLayer = 1;
        CollisionMask = 0;
        ZIndex = 4;

        BarrierSize = new Vector2(
            Mathf.Max(1f, BarrierSize.X),
            Mathf.Max(1f, BarrierSize.Y)
        );

        _collisionShape = new CollisionShape2D
        {
            Name = "CollisionShape2D",
            Shape = new RectangleShape2D
            {
                Size = BarrierSize
            },
            Disabled = !StartsLocked
        };

        AddChild(_collisionShape);
        SetLocked(StartsLocked);
        QueueRedraw();
    }

    public void SetLocked(bool locked)
    {
        IsLocked = locked;
        Visible = locked;

        if (GodotObject.IsInstanceValid(_collisionShape))
        {
            _collisionShape.SetDeferred(
                CollisionShape2D.PropertyName.Disabled,
                !locked
            );
        }
    }

    public override void _Draw()
    {
        Rect2 rectangle = new(
            -BarrierSize * 0.5f,
            BarrierSize
        );

        DrawRect(rectangle, new Color("#D93646"));
        DrawRect(rectangle, new Color("#FF8993"), false, 2f);
    }
}
