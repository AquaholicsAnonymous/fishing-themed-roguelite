using FishingThemedRoguelite.Systems;
using Godot;

namespace FishingThemedRoguelite.Entities;

public partial class EnemyOrb : CharacterBody2D
{
    [Export] public float Speed = 280f;
    [Export] public float Lifetime = 4f;
    [Export] public int Damage = 1;

    private Vector2 _direction;
    private Player _player;
    private GameLoop _gameLoop;

    public void Initialize(
        Vector2 direction,
        Player player,
        GameLoop gameLoop,
        PhysicsBody2D shooter)
    {
        _direction = direction.Normalized();
        _player = player;
        _gameLoop = gameLoop;

        AddCollisionExceptionWith(shooter);
    }

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
    }

    public override void _PhysicsProcess(double delta)
    {
        Lifetime -= (float)delta;

        if (Lifetime <= 0f ||
            !GodotObject.IsInstanceValid(_player) ||
            !_player.IsPlayerMovable)
        {
            QueueFree();
            return;
        }

        KinematicCollision2D hit = MoveAndCollide(
            _direction * Speed * (float)delta);

        if (hit == null)
        {
            return;
        }

        if (hit.GetCollider() == _player)
        {
            _gameLoop.TakeDamage(Damage);
        }

        QueueFree();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 10f, new Color(0.3f, 0.85f, 1f));
        DrawCircle(Vector2.Zero, 5f, Colors.White);
    }
}
