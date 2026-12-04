using Godot;
using System.Collections.Generic;

public partial class UIHostGame : Control
{
	public Label QuizNameLb { get; set; }
	public Label QuestionNumLb { get; set; }
	public Label TimerLb { get; set; }
	public Label QuestionTextLb { get; set; }
	public Button StopBtn { get; set; }
	public Button PauseBtn { get; set; }
	public Button NextBtn { get; set; }

	private VBoxContainer AnswersLog { get; set; }

	public override void _Ready()
	{
		QuizNameLb = GetNodeOrNull<Label>("%QuizName");
		QuestionNumLb = GetNodeOrNull<Label>("%QuestionNum");
		TimerLb = GetNodeOrNull<Label>("%Timer");
		QuestionTextLb = GetNodeOrNull<Label>("%QuestionText");
		StopBtn = GetNodeOrNull<Button>("%Stop");
		PauseBtn = GetNodeOrNull<Button>("%Pause");
		NextBtn = GetNodeOrNull<Button>("%Next");
		AnswersLog = GetNodeOrNull<VBoxContainer>("%AnswersLog");

		if (StopBtn != null) StopBtn.Pressed += OnStopPressed;
		if (PauseBtn != null) PauseBtn.Pressed += OnPausePressed;
		if (NextBtn != null) NextBtn.Pressed += OnNextPressed;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.HostQuestionStarted += OnQuestionStarted;
			GameManager.Instance.HostTimerUpdated += OnTimerUpdated;
			GameManager.Instance.HostAnswerReceived += OnAnswerReceived;
			GameManager.Instance.HostGameEnded += OnGameEnded;

			RefreshFromState();
		}
	}

	public override void _ExitTree()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.HostQuestionStarted -= OnQuestionStarted;
			GameManager.Instance.HostTimerUpdated -= OnTimerUpdated;
			GameManager.Instance.HostAnswerReceived -= OnAnswerReceived;
			GameManager.Instance.HostGameEnded -= OnGameEnded;
		}
	}

	private void RefreshFromState()
	{
		var gm = GameManager.Instance;
		if (gm == null) return;

		if (QuizNameLb != null)
			QuizNameLb.Text = gm.CurrentQuizName;

		if (gm.CurrentIndex >= 0)
		{
			if (QuestionNumLb != null)
				QuestionNumLb.Text = $"Вопрос {gm.CurrentIndex + 1} / {gm.TotalQuestions}";
			if (QuestionTextLb != null)
				QuestionTextLb.Text = gm.GetQuestionText();
		}
		else
		{
			if (QuestionNumLb != null) QuestionNumLb.Text = "Ожидание...";
			if (QuestionTextLb != null) QuestionTextLb.Text = "";
		}
	}

	private void OnQuestionStarted(int index, int total, string text, string[] answers, float duration)
	{
		if (QuizNameLb != null) QuizNameLb.Text = GameManager.Instance.CurrentQuizName;
		if (QuestionNumLb != null) QuestionNumLb.Text = $"Вопрос {index + 1} / {total}";
		if (QuestionTextLb != null) QuestionTextLb.Text = text;
		if (TimerLb != null) TimerLb.Text = Mathf.CeilToInt(duration).ToString();

		ClearLog();
	}

	private void OnTimerUpdated(float timeLeft)
	{
		if (TimerLb != null)
			TimerLb.Text = Mathf.CeilToInt(timeLeft).ToString();
	}

	private void OnAnswerReceived(long peerId, int answerId, bool isCorrect, int correctAnswerId)
	{
		string name = peerId == -1
			? "—"
			: NetworkManager.Instance.Players.GetValueOrDefault(peerId, $"ID {peerId}");

		string text = peerId == -1
			? $"⏰ Время вышло. Правильный: #{correctAnswerId + 1}"
			: $"{name}: {(isCorrect ? "✅ верно" : "❌ неверно")} (ответ #{answerId + 1})";

		AddLogLine(text);
	}

	private void OnGameEnded()
	{
		if (StopBtn != null) StopBtn.Disabled = true;
		if (PauseBtn != null) PauseBtn.Disabled = true;
		if (NextBtn != null) NextBtn.Disabled = true;
	}

	private void OnStopPressed()
	{
		GameManager.Instance.StopGame();
	}

	private void OnPausePressed()
	{
		GameManager.Instance.TogglePause();
		if (PauseBtn != null)
			PauseBtn.Text = GameManager.Instance.IsPaused ? "Продолжить" : "Пауза";
	}

	private void OnNextPressed()
	{
		GameManager.Instance.SkipQuestion();
	}

	private void AddLogLine(string text)
	{
		if (AnswersLog == null) return;
		var lbl = new Label { Text = text };
		AnswersLog.AddChild(lbl);
	}

	private void ClearLog()
	{
		if (AnswersLog == null) return;
		foreach (Node child in AnswersLog.GetChildren())
			child.QueueFree();
	}
}