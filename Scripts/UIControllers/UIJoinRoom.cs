using Godot;

public partial class UIJoinRoom : Control
{
	public LineEdit IPAdressLine { get; set; }
	public LineEdit RoomCodeLine { get; set; }
	public LineEdit NickNameLine { get; set; }
	public Button ConnectBtn { get; set; }

	public override void _Ready()
	{
		IPAdressLine = GetNodeOrNull<LineEdit>("%IPAdressLine");
		RoomCodeLine = GetNodeOrNull<LineEdit>("%RoomCodeLine");
		NickNameLine = GetNodeOrNull<LineEdit>("%NickNameLine");

		ConnectBtn = GetNodeOrNull<Button>("%Connect");
		ConnectBtn.Pressed += JoinRoom;

		EventBus.Instance.JoinedRoom += OnJoinedRoom;
		EventBus.Instance.JoinFailed += OnJoinFailed;
	}

	public override void _ExitTree()
	{
		EventBus.Instance.JoinedRoom -= OnJoinedRoom;
		EventBus.Instance.JoinFailed -= OnJoinFailed;
	}

	private void JoinRoom()
	{
		string ip = IPAdressLine.Text.Trim();
		string codeText = RoomCodeLine.Text.Trim();
		string nickName = NickNameLine.Text.Trim();

		if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(codeText) || string.IsNullOrEmpty(nickName))
			return;

		ConnectBtn.Disabled = true;
		NetworkManager.Instance.JoinServer(ip, codeText.ToInt(), nickName);
	}

	private void OnJoinedRoom()
	{
		EventBus.Instance.ClientTrueCode = RoomCodeLine.Text.Trim();
		EventBus.Instance.ClientName = NickNameLine.Text.Trim();
		GetTree().ChangeSceneToFile("res://Scenes/Client/PlayerLobby.tscn");
	}

	private void OnJoinFailed(string reason)
	{
		GD.PushWarning($"[UIJoinRoom] Ошибка входа: {reason}");
		if (ConnectBtn != null)
			ConnectBtn.Disabled = false;
	}
}
