using Godot;
using System;

public partial class UIMain : Control
{
	public Button CreateRoomBtn { get; set; }
	public Button ConnectBtn { get; set; }

	public override void _Ready()
	{
		CreateRoomBtn = GetNodeOrNull<Button>("%CreateRoom");
		CreateRoomBtn.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/Host/CreateRoom.tscn");

		ConnectBtn = GetNodeOrNull<Button>("%Connect");
		ConnectBtn.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/Client/JoinRoom.tscn");
	}
}
