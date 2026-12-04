using Godot;

public partial class SceneChangeHandler : Node
{
	public override void _Ready()
	{
		EventBus.Instance.SceneChangeRequested += OnSceneChangeRequested;
	}

	public override void _ExitTree()
	{
		if (EventBus.Instance != null)
			EventBus.Instance.SceneChangeRequested -= OnSceneChangeRequested;
	}

	private void OnSceneChangeRequested(string scenePath)
	{
		GD.Print($"[SceneChangeHandler] Переход на: {scenePath}");

		if (!ResourceLoader.Exists(scenePath))
		{
			GD.PrintErr($"[SceneChangeHandler] Сцена не найдена: {scenePath}");
			return;
		}

		var err = GetTree().ChangeSceneToFile(scenePath);
		if (err != Error.Ok)
			GD.PrintErr($"[SceneChangeHandler] Ошибка смены сцены '{scenePath}': {err}");
		else
			GD.Print($"[SceneChangeHandler] Сцена сменена: {scenePath}");
	}
}