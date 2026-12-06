using FishingThemedRoguelite.Autoloads;
using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class DeathScreen : CanvasLayer
{
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScreenScenePath { get; set; }

    [Export(PropertyHint.File, "*.tscn")]
    public string MainMenuScenePath { get; set; }

    private ColorRect _backgroundDim;
    private PanelContainer _menuPanel;

    private static readonly NodePath ModulateA = "modulate:a";
    private static readonly NodePath ScalePath = new(Control.PropertyName.Scale);

    public override void _Ready()
    {
        _backgroundDim = GetNode<ColorRect>("ColorRect");
        _menuPanel = GetNode<PanelContainer>("PanelContainer");

        VisibilityChanged += OnVisibilityChanged;
    }

    private async void OnVisibilityChanged()
    {
        if (Visible)
        {
            if (PauseManager.Instance != null)
            {
                PauseManager.Instance.CanPause = false;
            }

            _backgroundDim.Modulate = new Color(1, 1, 1, 0);
            _menuPanel.Modulate = new Color(1, 1, 1, 0);

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            PlayShowAnimation();
        }
        else if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = true;
        }
    }

    public void PlayShowAnimation()
    {
        _backgroundDim.Modulate = new Color(1, 1, 1, 0);
        _menuPanel.Modulate = new Color(1, 1, 1, 0);
        _menuPanel.Scale = new Vector2(0.9f, 0.9f);
        _menuPanel.PivotOffset = _menuPanel.Size / 2;

        Tween tween = CreateTween();
        tween.SetPauseMode(Tween.TweenPauseMode.Process);
        tween.SetParallel(true);

        tween
            .TweenProperty(_backgroundDim, ModulateA, 1.0f, 0.4f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);

        tween
            .TweenProperty(_menuPanel, ModulateA, 1.0f, 0.6f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);

        tween
            .TweenProperty(_menuPanel, ScalePath, Vector2.One, 0.6f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
    }

    public void OnContinueButtonPressed()
    {
        GetTree().Paused = false;
        _ = SceneManager.Instance.ChangeToScene(GameScreenScenePath, ScreenOverlayManager.Instance.FadeIn());
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Paused = false;
        _ = SceneManager.Instance.ChangeToScene(MainMenuScenePath, ScreenOverlayManager.Instance.FadeIn());
    }

    public override void _ExitTree()
    {
        if (PauseManager.Instance != null)
        {
            PauseManager.Instance.CanPause = true;
            PauseManager.Instance.IsPaused = false;
        }
    }
}
