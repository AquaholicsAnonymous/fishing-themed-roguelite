using Godot;

public interface ISceneService
{
    bool ChangeScene(PackedScene targetScene);
    void Quit();
    void LogError(string message);
}
