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

		int code = NetworkManager.Instance.CreateServer();
		RoomCodeLb.Text = code.ToString();
	}

	public override void _ExitTree()
	{
		EventBus.Instance.PlayersListUpdated -= UpdatePlayersUI;
	}

	private void UpdatePlayersUI()
	{
		var players = NetworkManager.Instance.Players;

		if (PlayerCountLb != null)
		{
			PlayerCountLb.Text = $"\nИгроки: {players.Count - 1} / {NetworkManager.Instance.MaxPlayers}";
		}

		if (PlayersList != null)
		{
			foreach (Node child in PlayersList.GetChildren())
			{
				child.QueueFree();
			}

			foreach (var player in players)
			{
				var playerLabel = new Label();

				if (player.Value == "Host") continue;
				playerLabel.Text = $"{player.Value}";
				
				PlayersList.AddChild(playerLabel);
			}
		}
	}
}
