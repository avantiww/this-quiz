using System.Net;
using Godot;

public partial class UIHostLobby : Control
{
	public Label IPLb { get; set; }
	public Label RoomCodeLb { get; set; }
	public Label PlayerCountLb { get; set; }
	public VBoxContainer PlayersList { get; set; }
	public Button StartGameBtn { get; set; }

	public override void _Ready()
	{
		IPLb = GetNodeOrNull<Label>("%Ip");
		RoomCodeLb = GetNodeOrNull<Label>("%RoomCode");
		PlayerCountLb = GetNodeOrNull<Label>("%PlayersCount");
		PlayersList = GetNodeOrNull<VBoxContainer>("%PlayersList");
		StartGameBtn = GetNodeOrNull<Button>("%StartGame");

		IPLb.Text = $"IP: {GetLocalIPv4()}";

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

	private string GetLocalIPv4()
	{
		foreach (string ip in IP.GetLocalAddresses())
		{
			if (ip.Contains('.') && !ip.StartsWith("127."))
			{
				if (ip.StartsWith("192.168.") || ip.StartsWith("10.") || ip.StartsWith("172."))
				{
				return ip;
				}
			}
		}

		return "127.0.0.1";
	}

	private void OnStartGamePressed()
	{
		var quiz = QuizManager.Instance.LoadQuizByName(EventBus.Instance.CurrentQuizName);
		if (quiz == null)
		{
			GD.PrintErr("[UIHostLobby] Не удалось загрузить квиз.");
			return;
		}

		if (NetworkManager.Instance.Players.Count < 1)
		{
			return;
		}

		StartGameBtn.Disabled = true;
		GameManager.Instance.StartGame(quiz, NetworkManager.Instance.Players.Keys);
	}

	private void UpdatePlayersUI()
	{
		var players = NetworkManager.Instance.Players;

		if (PlayerCountLb != null)
			PlayerCountLb.Text = $"\nИгроки: {players.Count} / {NetworkManager.Instance.MaxPlayers}";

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