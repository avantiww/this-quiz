using Godot;

public partial class EventBus : Node
{
	public static EventBus Instance { get; private set; }

	public string CurrentQuizName { get; set; }
	public string ClientTrueCode { get; set; }
	public string ClientName { get; set; }

	[Signal] public delegate void CreateRoomEventHandler();
	[Signal] public delegate void QuizSelectedEventHandler(string quizName);
	[Signal] public delegate void JoinedRoomEventHandler();
	[Signal] public delegate void PlayersListUpdatedEventHandler();
	[Signal] public delegate void JoinFailedEventHandler(string reason);

	[Signal] public delegate void QuestionReceivedEventHandler(
		int index, int total, string text, string[] answers, float duration);

	[Signal] public delegate void AnswerResultEventHandler(
		long peerId, int answerId, bool isCorrect, int correctAnswerId);

	[Signal] public delegate void GameFinishedEventHandler();
	[Signal] public delegate void SceneChangeRequestedEventHandler(string scenePath);
	[Signal] public delegate void PauseChangedEventHandler(bool paused);

	[Signal] public delegate void ResultsReadyEventHandler();

	public override void _EnterTree() => Instance = this;
}