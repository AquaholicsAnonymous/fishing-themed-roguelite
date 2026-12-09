using Godot;

namespace FishingThemedRoguelite.Entities;

public partial class Player : CharacterBody2D
{
    [Export] public float MoveSpeed = 300f;
    [Export] public float DashSpeed = 750f;
    [Export] public float DashDuration = 0.18f;
    [Export] public float DashCooldown = 0.65f;

    public bool IsPlayerMovable = true;

    public bool IsDashing { get; private set; }
    public bool IsInvulnerable => IsPlayerMovable && IsDashing;

    private Vector2 _dashDirection;
    private Vector2 _lastMoveDirection = Vector2.Down;
    private float _dashTimeLeft;
    private float _cooldownLeft;

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        if (!IsPlayerMovable)
        {
            Velocity = Vector2.Zero;
            IsDashing = false;
            _dashTimeLeft = 0f;
            return;
        }

        if (IsDashing)
        {
            _dashTimeLeft -= dt;

            if (_dashTimeLeft <= 0f)
            {
                IsDashing = false;
                _cooldownLeft = Mathf.Max(0f, DashCooldown);
            }
        }
        else
        {
            _cooldownLeft = Mathf.Max(0f, _cooldownLeft - dt);
        }

        Vector2 direction = Input.GetVector(
            "move_left",
            "move_right",
            "move_forward",
            "move_backward"
        );

        if (direction != Vector2.Zero)
        {
            _lastMoveDirection = direction.Normalized();
        }

        if (!IsDashing &&
            _cooldownLeft <= 0f &&
            Input.IsActionJustPressed("dash"))
        {
            _dashDirection = _lastMoveDirection;
            _dashTimeLeft = Mathf.Max(0.01f, DashDuration);
            IsDashing = true;
        }

        Velocity = IsDashing
            ? _dashDirection * DashSpeed
            : direction * MoveSpeed;

        MoveAndSlide();
    }
}
