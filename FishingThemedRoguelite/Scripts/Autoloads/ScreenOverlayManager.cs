using Godot;
using System;
using System.Threading.Tasks;

namespace FishingThemedRoguelite.Autoloads;

public partial class ScreenOverlayManager : CanvasLayer
{
    [Export]
    private ColorRect _colorRect;

    [Export]
    private AnimationPlayer _animationPlayer;

    public static ScreenOverlayManager Instance { get; private set; }

    public override void _Ready()
    {
        Instance = this;

        if (_colorRect != null)
        {
            _colorRect.Color = new Color(1, 1, 1, 0);
            _colorRect.MouseFilter = Control.MouseFilterEnum.Ignore;
        }
    }

    public async Task FadeIn()
    {
        if (_animationPlayer == null)
        {
            return;
        }

        _colorRect.MouseFilter = Control.MouseFilterEnum.Stop;
        _animationPlayer.Play("fade_in");
        await ToSignal(_animationPlayer, AnimationPlayer.SignalName.AnimationFinished);
    }

    public async Task FadeOut()
    {
        if (_animationPlayer == null)
        {
            return;
        }

        _animationPlayer.Play("fade_out");
        await ToSignal(_animationPlayer, AnimationPlayer.SignalName.AnimationFinished);
        _colorRect.MouseFilter = Control.MouseFilterEnum.Ignore;
    }
}
