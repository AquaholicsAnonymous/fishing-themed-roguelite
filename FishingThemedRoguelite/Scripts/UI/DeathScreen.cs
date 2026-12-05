using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class DeathScreen : CanvasLayer
{
    private ColorRect _backgroundDim;
	private PanelContainer _menuPanel;
	
	public override void _Ready()
    {
        _backgroundDim = GetNode<ColorRect>("ColorRect");
		_menuPanel = GetNode<PanelContainer>("PanelContainer");

		VisibilityChanged += OnVisibilityChanged;
    }

	private async void OnVisiblityChanged()
	{
		if (Visible)
		{
			if(PauseMenu.Instance != null)
			{
				PauseMenu.Instance.CanPause = false;
			}

			_backgroundDim.Modulate = new Color(1, 1, 1, 0);
			_menuPanel.Modulate = new Color(1, 1, 1, 0);

			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			
			PlayShowAnimation();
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
		    .TweenProperty(_backgroundDim, "modulate:a", 1.0f, 0.4f)
		    .SetTrans(Tween.TransitionType.Sine)
		    .SetEase(Tween.EaseType.Out);

        tween
            .TweenProperty(_menuPanel, "modulate:a", 1.0f, 0.6f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.

        tween
            .TweenProperty(_backgroundDim, Node2D.PropertyName.Scale, Vector2.One, 0.6f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
	}

	private void OnContinueButtonPressed()
    {
        GetTree().Paused = false;

		GetTree().ChangeSceneToFile("uid://d04iphpirleet");
    }

    public void OnQuitButtonPressed()
    {
        GetTree().Paused = false;

		GetTree().ChangeSceneToFile("uid://lal7mifx14re");
    }

	public override void _ExitTree()
	{
    	if (PauseMenu.Instance != null)
    	{
    	    PauseMenu.Instance.CanPause = true;
    	}
	}
}
