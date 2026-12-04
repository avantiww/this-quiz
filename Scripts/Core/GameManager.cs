using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class GameManager : Node
{
	public static GameManager Instance { get; private set; }

	[Signal] public delegate void HostQuestionStartedEventHandler(
		int index, int total, string text, string[] answers, float duration);
	[Signal] public delegate void HostTimerUpdatedEventHandler(float timeLeft);
	[Signal] public delegate void HostAnswerReceivedEventHandler(
		long peerId, int answerId, bool isCorrect, int correctAnswerId);
	[Signal] public delegate void HostGameEndedEventHandler();

	private Quiz _quiz;
	private List<Question> _shuffledQuestions;
	private int _currentIndex = -1;
	private float _questionDuration = 15f;

	public Dictionary<long, int> Scores { get; } = new();

	private HashSet<long> _answeredThisQuestion = new();
	private bool _gameActive = false;
	private bool _paused = false;

	private float _timeLeft;
	private bool _timerTicking = false;

	private const string HostGameScenePath = "res://Scenes/Host/HostGame.tscn";
	private const string ClientQuestionScenePath = "res://Scenes/Client/QuestionScreen.tscn";
	private const string ResultsScenePath = "res://Scenes/Results.tscn";
	private const string MainScenePath = "res://Scenes/Main.tscn";

	public override void _EnterTree() => Instance = this;

	public override void _Process(double delta)
	{
		if (!_timerTicking || _paused) return;

		_timeLeft -= (float)delta;
		if (_timeLeft < 0) _timeLeft = 0;

		EmitSignal(SignalName.HostTimerUpdated, _timeLeft);

		if (_timeLeft <= 0)
		{
			_timerTicking = false;
			OnQuestionTimeout();
		}
	}

	public string CurrentQuizName => _quiz?.QuizName ?? "";
	public int CurrentIndex => _currentIndex;
	public int TotalQuestions => _shuffledQuestions?.Count ?? 0;
	public float QuestionDuration => _questionDuration;
	public bool IsPaused => _paused;
	public bool IsGameActive => _gameActive;

	public string GetQuestionText()
	{
		if (_shuffledQuestions == null || _currentIndex < 0 || _currentIndex >= _shuffledQuestions.Count)
			return "";
		return _shuffledQuestions[_currentIndex].QuestionText;
	}

	public void StartGame(Quiz quiz, IEnumerable<long> peerIds)
	{
		if (!Multiplayer.IsServer()) return;

		_quiz = quiz;
		_gameActive = true;
		_paused = false;
		_currentIndex = -1;

		_shuffledQuestions = quiz.Questions.OrderBy(_ => GD.Randf()).ToList();
		foreach (var q in _shuffledQuestions)
			q.Answers = q.Answers.OrderBy(_ => GD.Randf()).ToList();

		Scores.Clear();
		foreach (var id in peerIds) Scores[id] = 0;

		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.RequestSceneChange), ClientQuestionScenePath);

		EventBus.Instance.EmitSignal(
			EventBus.SignalName.SceneChangeRequested, HostGameScenePath);

		GetTree().CreateTimer(1.5).Timeout += NextQuestion;
	}

	public void NextQuestion()
	{
		if (!_gameActive) return;

		_timerTicking = false;
		_currentIndex++;

		if (_currentIndex >= _shuffledQuestions.Count)
		{
			EndGame();
			return;
		}

		_answeredThisQuestion.Clear();
		_paused = false;

		NetworkManager.Instance.Rpc(nameof(NetworkManager.SetClientPause), false);

		var q = _shuffledQuestions[_currentIndex];
		var texts = q.Answers.Select(a => a.AnswerText).ToArray();

		_timeLeft = _questionDuration;
		_timerTicking = true;

		EmitSignal(SignalName.HostQuestionStarted,
			_currentIndex, _shuffledQuestions.Count, q.QuestionText, texts, _questionDuration);
		EmitSignal(SignalName.HostTimerUpdated, _timeLeft);

		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.ShowQuestion),
			_currentIndex, _shuffledQuestions.Count,
			q.QuestionText, texts, _questionDuration);
	}

	public void TogglePause()
	{
		if (!_gameActive || _currentIndex < 0) return;
		_paused = !_paused;
		NetworkManager.Instance.Rpc(nameof(NetworkManager.SetClientPause), _paused);
	}

	public void SkipQuestion()
	{
		if (!_gameActive) return;
		_timerTicking = false;
		_paused = false;

		var q = _shuffledQuestions[_currentIndex];
		int correctId = q.Answers.FindIndex(a => a.IsTrue);
		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.BroadcastAnswerResult), -1L, -1, false, correctId);

		GetTree().CreateTimer(1.0).Timeout += NextQuestion;
	}

	public void StopGame()
	{
		_gameActive = false;
		_timerTicking = false;
		EndGame();
	}

	private void EndGame()
	{
		if (!Multiplayer.IsServer()) return;

		_gameActive = false;
		_timerTicking = false;
		EmitSignal(SignalName.HostGameEnded);

		var peerIds = Scores.Keys.ToArray();
		var scores = Scores.Values.ToArray();
		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.BroadcastResults), peerIds, scores);

		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.RequestSceneChange), ResultsScenePath);

		EventBus.Instance.EmitSignal(
			EventBus.SignalName.SceneChangeRequested, ResultsScenePath);
	}

	public void ReturnAllToMain()
	{
		if (!Multiplayer.IsServer()) return;

		NetworkManager.Instance.Rpc(nameof(NetworkManager.ReturnToMainClient));
		EventBus.Instance.EmitSignal(
			EventBus.SignalName.SceneChangeRequested, MainScenePath);
	}

	private void OnQuestionTimeout()
	{
		if (!_gameActive) return;

		var q = _shuffledQuestions[_currentIndex];
		int correctId = q.Answers.FindIndex(a => a.IsTrue);
		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.BroadcastAnswerResult), -1L, -1, false, correctId);

		GetTree().CreateTimer(1.5).Timeout += NextQuestion;
	}

	public void HandleAnswer(long peerId, int answerId)
	{
		if (!_gameActive || _currentIndex < 0 || _currentIndex >= _shuffledQuestions.Count) return;
		if (_answeredThisQuestion.Contains(peerId)) return;

		_answeredThisQuestion.Add(peerId);

		var q = _shuffledQuestions[_currentIndex];
		bool isCorrect = answerId >= 0 && answerId < q.Answers.Count && q.Answers[answerId].IsTrue;
		int correctId = q.Answers.FindIndex(a => a.IsTrue);

		if (isCorrect)
		{
			Scores.TryGetValue(peerId, out int cur);
			Scores[peerId] = cur + 100;
		}

		EmitSignal(SignalName.HostAnswerReceived, peerId, answerId, isCorrect, correctId);
		NetworkManager.Instance.Rpc(
			nameof(NetworkManager.BroadcastAnswerResult), peerId, answerId, isCorrect, correctId);
	}
}