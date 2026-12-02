using Godot;

public partial class UIPlayerLobby : Control
{
	[Export] public PackedScene PlayerCardScene { get; set; }

	public GridContainer PlayersContainer { get; set; }
	public Label RoomCode { get; set; }

	public override void _Ready()
	{
		PlayersContainer = GetNodeOrNull<GridContainer>("%PlayersContainer");
		RoomCode = GetNodeOrNull<Label>("%RoomCode");
		
		if (RoomCode != null)
			RoomCode.Text = $"Комната: {EventBus.Instance.ClientTrueCode}";

		EventBus.Instance.PlayersListUpdated += UpdatePlayersGrid;

		UpdatePlayersGrid();
	}

	public override void _ExitTree()
	{
		EventBus.Instance.PlayersListUpdated -= UpdatePlayersGrid;
	}

	private void UpdatePlayersGrid()
	{
		if (PlayersContainer == null || PlayerCardScene == null)
		{
			GD.PrintErr("[UIPlayerLobby] Не назначен PlayersContainer или PlayerCardScene!");
			return;
		}

		foreach (Node child in PlayersContainer.GetChildren())
		{
			child.QueueFree();
		}

		foreach (var player in NetworkManager.Instance.Players)
		{
			PlayerCard playerPanel = PlayerCardScene.Instantiate<PlayerCard>();

			if (player.Value == "Host") continue;
			PlayersContainer.AddChild(playerPanel);
			
			playerPanel.SetName(player.Value);
		}
	}
}
