using Godot;
using System.Collections.Generic;

public partial class UICreateRoom : Control
{
	public OptionButton QuizzesOpBtn { get; set; }
	public Button CreateBtn { get; set; }

	public override void _Ready()
	{
		EventBus.Instance.EmitSignal(EventBus.SignalName.CreateRoom);

		QuizzesOpBtn = GetNodeOrNull<OptionButton>("%Quizzes");
		LoadQuizzesIntoDropdown();
		
		CreateBtn = GetNodeOrNull<Button>("%Create");
		CreateBtn.Pressed += () =>
		{
			if (QuizzesOpBtn.ItemCount == 0)
			{
				GD.PushWarning("[UICreateRoom] В списке тестов нет тестов!");
				return;
			}
			EventBus.Instance.CurrentQuizName = QuizzesOpBtn.GetItemText(QuizzesOpBtn.Selected);

			GetTree().ChangeSceneToFile("res://Scenes/Host/HostLobby.tscn");
			GD.Print($"[UICreateRoom] Выбран квиз: {EventBus.Instance.CurrentQuizName}");
		};
	}

	private void LoadQuizzesIntoDropdown()
	{
		if (QuizzesOpBtn == null)
		{
			GD.PrintErr("[UICreateRoom] Узел %Quizzes не найден!");
			return;
		}

		QuizzesOpBtn.Clear();

		List<string> quizNames = QuizManager.Instance.GetAllQuizNames();

		foreach (string name in quizNames)
		{
			QuizzesOpBtn.AddItem(name);
		}
	}
}
