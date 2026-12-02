using Godot;

public enum SceneId
{
    MainMenu,
    GameScreen,
    Area1
}

public interface ISceneService
{
    bool ChangeScene(SceneId sceneId);
    void Quit();
    void LogError(string message);
}
