using Godot;
using System;

public partial class SceneChanger : Node, ISceneService
{
	public static ISceneService Instance { get; private set; }

	[Export]
    public PackedScene MainMenuScene { get; set; }

    [Export]
    public PackedScene GameScreenScene { get; set; }

	[Export]
    public PackedScene Area1Scene { get; set; }

	public override void _Ready()
	{
		Instance = this;
	}

	public bool ChangeScene(SceneId sceneId)
	{
		PackedScene target = sceneId switch
		{
			SceneId.MainMenu => MainMenuScene,
            SceneId.GameScreen => GameScreenScene,
			SceneId.Area1 => Area1Scene,
            _ => null
		};
		
		if (target == null)
        {
            return false;
        }

        return GetTree().ChangeSceneToPacked(target) == Error.Ok;
	}

	public void Quit()
    {
        GetTree().Quit();
    }

	public void LogError(string message)
    {
        GD.PushError(message);
    }
}
