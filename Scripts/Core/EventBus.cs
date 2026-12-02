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

	public override void _EnterTree()
	{
		Instance = this;
	}
}
