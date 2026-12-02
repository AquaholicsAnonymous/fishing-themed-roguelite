using Godot;

public class MainMenuLogic
{
    private readonly ISceneService _sceneService;

    public MainMenuLogic(ISceneService sceneService)
    {
        _sceneService = sceneService;
    }

    public void Play()
    {
        if (!_sceneService.ChangeScene(SceneId.GameScreen))
        {
            _sceneService.LogError($"Failed to change scene to {SceneId.GameScreen}.");
        }
    }

    public void Quit()
    {
        _sceneService.Quit();
    }
}
