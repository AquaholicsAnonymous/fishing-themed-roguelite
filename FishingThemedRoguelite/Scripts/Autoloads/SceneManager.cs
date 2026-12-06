using Godot;
using System;
using System.Security.Authentication.ExtendedProtection;
using System.Threading.Tasks;

namespace FishingThemedRoguelite.Autoloads;

public partial class SceneManager : Node
{
    public static SceneManager Instance { get; private set; }

    private bool _isTransitioning = false;

    public override void _Ready()
    {
        Instance = this;
    }

    public async Task ChangeToScene(string scenePath, Task preTransitionTask = null, bool autoFadeOut = true)
    {
        if (_isTransitioning)
        {
            return;
        }
        _isTransitioning = true;

        try
        {
            if (preTransitionTask != null)
            {
                await preTransitionTask;
            }

            Error err = GetTree().ChangeSceneToFile(scenePath);
            if (err != Error.Ok)
            {
                GD.PushError($"SceneManager failed to load '{scenePath}': {err}");
                return;
            }

            if (autoFadeOut && ScreenOverlayManager.Instance != null)
            {
                await ScreenOverlayManager.Instance.FadeOut();
            }
        }
        finally
        {
            _isTransitioning = false;
        }
    }

    public async Task ChangeToScene(PackedScene scene, Task preTransitionTask = null, bool autoFadeOut = true)
    {
        if (_isTransitioning)
        {
            return;
        }
        _isTransitioning = true;

        try
        {
            if (preTransitionTask != null)
            {
                await preTransitionTask;
            }

            Error err = GetTree().ChangeSceneToPacked(scene);
            if (err != Error.Ok)
            {
                GD.PushError($"SceneManager failed to load '{scene.ResourcePath}': {err}");
                return;
            }

            if (autoFadeOut && ScreenOverlayManager.Instance != null)
            {
                await ScreenOverlayManager.Instance.FadeOut();
            }
        }
        finally
        {
            _isTransitioning = false;
        }
    }
}
