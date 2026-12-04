using System.Net;
using Godot;

public partial class UIHostLobby : Control
{
	public Label RoomCodeLb { get; set; }
	public Label PlayerCountLb { get; set; }
	public VBoxContainer PlayersList { get; set; }
	public Button StartGameBtn { get; set; }

	public override void _Ready()
	{
		RoomCodeLb = GetNodeOrNull<Label>("%RoomCode");
		PlayerCountLb = GetNodeOrNull<Label>("%PlayersCount");
		PlayersList = GetNodeOrNull<VBoxContainer>("%PlayersList");
		StartGameBtn = GetNodeOrNull<Button>("%StartGame");

		EventBus.Instance.PlayersListUpdated += UpdatePlayersUI;

		if (StartGameBtn != null)
			StartGameBtn.Pressed += OnStartGamePressed;

		int code = NetworkManager.Instance.CreateServer();
		RoomCodeLb.Text = code.ToString();
	}

	public override void _ExitTree()
	{
		EventBus.Instance.PlayersListUpdated -= UpdatePlayersUI;
	}

	private void OnStartGamePressed()
	{
		if (NetworkManager.Instance.Players.Count < 2)
		{
			GD.PushWarning("[UIHostLobby] Нужно минимум 2 игрока.");
			return;
		}

		var quiz = QuizManager.Instance.LoadQuizByName(EventBus.Instance.CurrentQuizName);
		if (quiz == null)
		{
			GD.PrintErr("[UIHostLobby] Не удалось загрузить квиз.");
			return;
		}

		StartGameBtn.Disabled = true;
		GameManager.Instance.StartGame(quiz, NetworkManager.Instance.Players.Keys);
	}

	private void UpdatePlayersUI()
	{
		var players = NetworkManager.Instance.Players;

		if (PlayerCountLb != null)
			PlayerCountLb.Text = $"\nИгроки: {players.Count - 1} / {NetworkManager.Instance.MaxPlayers}";

		if (PlayersList != null)
		{
			foreach (Node child in PlayersList.GetChildren())
				child.QueueFree();

			foreach (var player in players)
			{
				if (player.Value == "Host") continue;

				var playerLabel = new Label();
				playerLabel.Text = $"{player.Value}";
				PlayersList.AddChild(playerLabel);
			}
		}
	}
}