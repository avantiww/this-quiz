using Godot;

public partial class UIQuestionScreen : Control
{
	[Export] public PackedScene AnswerButtonScene { get; set; }

	private Label QuestionNumLb { get; set; }
	private Label TimerLb { get; set; }
	private Label QuestionTextLb { get; set; }
	private GridContainer AnswBtnContainer { get; set; }
	private Panel PauseOverlay { get; set; }

	private float _timeLeft;
	private bool _timerRunning;
	private bool _answered;
	private bool _paused;

	public override void _Ready()
	{
		GD.Print("[UIQuestionScreen] _Ready вызван!");

		QuestionNumLb = GetNodeOrNull<Label>("%QuestionNum");
		TimerLb = GetNodeOrNull<Label>("%Timer");
		QuestionTextLb = GetNodeOrNull<Label>("%QuestionText");
		AnswBtnContainer = GetNodeOrNull<GridContainer>("%AnswBtnContainer");
		PauseOverlay = GetNodeOrNull<Panel>("%PauseOverlay");

		if (AnswerButtonScene == null)
			GD.PrintErr("[UIQuestionScreen] AnswerButtonScene не назначен в инспекторе!");

		EventBus.Instance.QuestionReceived += OnQuestionReceived;
		EventBus.Instance.AnswerResult += OnAnswerResult;
		EventBus.Instance.PauseChanged += OnPauseChanged;

		if (PauseOverlay != null)
			PauseOverlay.Visible = false;
	}

	public override void _ExitTree()
	{
		if (EventBus.Instance != null)
		{
			EventBus.Instance.QuestionReceived -= OnQuestionReceived;
			EventBus.Instance.AnswerResult -= OnAnswerResult;
			EventBus.Instance.PauseChanged -= OnPauseChanged;
		}
	}

	public override void _Process(double delta)
	{
		if (!_timerRunning || _paused) return;

		_timeLeft -= (float)delta;
		if (_timeLeft < 0) _timeLeft = 0;
		if (TimerLb != null)
			TimerLb.Text = Mathf.CeilToInt(_timeLeft).ToString();

		if (_timeLeft <= 0)
		{
			_timerRunning = false;
			DisableAllButtons();
		}
	}

	private void OnPauseChanged(bool paused)
	{
		_paused = paused;
		if (PauseOverlay != null)
			PauseOverlay.Visible = paused;
	}

	private void OnQuestionReceived(int index, int total, string text, string[] answers, float duration)
	{
		GD.Print($"[UIQuestionScreen] Получен вопрос {index + 1}/{total}: {text}");

		if (QuestionNumLb != null) QuestionNumLb.Text = $"Вопрос {index + 1} / {total}";
		if (QuestionTextLb != null) QuestionTextLb.Text = text;

		_timeLeft = duration;
		_timerRunning = true;
		_answered = false;
		_paused = false;

		if (PauseOverlay != null) PauseOverlay.Visible = false;

		if (AnswBtnContainer == null) return;

		foreach (Node child in AnswBtnContainer.GetChildren())
			child.QueueFree();

		if (AnswerButtonScene == null)
		{
			GD.PrintErr("[UIQuestionScreen] Нет AnswerButtonScene — кнопки не созданы.");
			return;
		}

		for (int i = 0; i < answers.Length; i++)
		{
			int answerId = i;
			var btn = AnswerButtonScene.Instantiate<AnswerButton>();
			btn.SetText(answers[i]);
			btn.Pressed += () => OnAnswerPressed(answerId);
			AnswBtnContainer.AddChild(btn);
		}
	}

	private void OnAnswerPressed(int answerId)
	{
		if (_answered || !_timerRunning || _paused) return;
		_answered = true;
		DisableAllButtons();

		NetworkManager.Instance.RpcId(1, nameof(NetworkManager.SubmitAnswer), answerId);
	}

	private void DisableAllButtons()
	{
		if (AnswBtnContainer == null) return;
		foreach (Node child in AnswBtnContainer.GetChildren())
			if (child is Button b) b.Disabled = true;
	}

	private void OnAnswerResult(long peerId, int answerId, bool isCorrect, int correctAnswerId)
	{
		if (AnswBtnContainer == null) return;
		var children = AnswBtnContainer.GetChildren();

		if (correctAnswerId >= 0 && correctAnswerId < children.Count)
		{
			if (children[correctAnswerId] is Button correctBtn)
				correctBtn.Modulate = new Color(0.4f, 1f, 0.4f);
		}

		if (peerId == Multiplayer.GetUniqueId() && !isCorrect
			&& answerId >= 0 && answerId < children.Count)
		{
			if (children[answerId] is Button myBtn)
				myBtn.Modulate = new Color(1f, 0.4f, 0.4f);
		}

		DisableAllButtons();
	}
}