using Godot;
using System.Collections.Generic;

public partial class NetworkManager : Node
{
	public static NetworkManager Instance { get; private set; }

	[Export] public int Port = 8910;
	[Export] public int MaxPlayers = 8;

	public int RoomCode { get; private set; }
	public string LocalNickName { get; private set; }
	
	// Словарь всех игроков в комнате: PeerID -> NickName
	public Dictionary<long, string> Players { get; private set; } = new();

	private int _expectedCode;

	public override void _EnterTree()
	{
		Instance = this;
	}

	public override void _Ready()
	{
		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
	}

	public int CreateServer(string hostNickName = "Host")
	{
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateServer(Port, MaxPlayers);

		if (error != Error.Ok)
		{
			GD.PrintErr($"[NetworkManager] Ошибка создания сервера: {error}");
			return -1;
		}

		Multiplayer.MultiplayerPeer = peer;
		RoomCode = GD.RandRange(100000, 999999);
		LocalNickName = hostNickName;

		Players.Clear();
		Players[1] = hostNickName; // У сервера в Godot всегда ID = 1

		GD.Print($"[NetworkManager] Сервер запущен. Код: {RoomCode}, Хост: {hostNickName}");
		return RoomCode;
	}

	public void JoinServer(string ipAddress, int roomCode, string nickName)
	{
		_expectedCode = roomCode;
		LocalNickName = nickName;

		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateClient(ipAddress, Port);

		if (error != Error.Ok)
		{
			GD.PrintErr($"[NetworkManager] Не удалось инициировать подключение: {error}");
			return;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print($"[NetworkManager] Подключаемся к {ipAddress}:{Port} как '{nickName}'...");
	}

	private void OnConnectedToServer()
	{
		// Отправляем хосту одновременно и код комнаты, и свой никнейм
		RpcId(1, nameof(VerifyAndRegisterPlayer), _expectedCode, LocalNickName);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false)]
	private void VerifyAndRegisterPlayer(int clientCode, string nickName)
	{
		if (!Multiplayer.IsServer()) return;

		int senderId = Multiplayer.GetRemoteSenderId();

		if (clientCode == RoomCode)
		{
			Players[senderId] = nickName;
			GD.Print($"[NetworkManager] Игрок '{nickName}' (ID: {senderId}) вошел в комнату!");

			// Рассылаем всем игрокам обновленный список участников
			foreach (var player in Players)
			{
				Rpc(nameof(SyncPlayerData), player.Key, player.Value);
			}

			RpcId(senderId, nameof(OnJoinSuccess));
		}
		else
		{
			GD.PushWarning($"[NetworkManager] Игрок {senderId} ввел неверный код ({clientCode}).");
			Multiplayer.MultiplayerPeer.DisconnectPeer(senderId);
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	private void SyncPlayerData(long peerId, string nickName)
	{
		Players[peerId] = nickName;
		// Уведомляем UI, что список игроков обновился
		EventBus.Instance.EmitSignal(EventBus.SignalName.PlayersListUpdated);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	private void OnJoinSuccess()
	{
		GD.Print("[NetworkManager] Успешный вход в комнату!");
		// Уведомляем клиента, что можно переходить на сцену лобби
		EventBus.Instance.EmitSignal(EventBus.SignalName.JoinedRoom);
	}

	private void OnPeerConnected(long id)
	{
		GD.Print($"[NetworkManager] Пир подключился: {id}");
	}

	private void OnPeerDisconnected(long id)
	{
		if (Players.ContainsKey(id))
		{
			Players.Remove(id);
			// Если игрок вышел — тоже обновляем список на экране
			EventBus.Instance.EmitSignal(EventBus.SignalName.PlayersListUpdated);
		
			// Сообщаем остальным клиентам, что игрок удален
			if (Multiplayer.IsServer())
			{
				Rpc(nameof(RemovePlayerFromClients), id);
			}
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	private void RemovePlayerFromClients(long peerId)
	{
		if (Players.ContainsKey(peerId))
		{
			Players.Remove(peerId);
			EventBus.Instance.EmitSignal(EventBus.SignalName.PlayersListUpdated);
		}
	}

	private void OnConnectionFailed()
	{
		GD.PrintErr("[NetworkManager] Ошибка подключения к серверу.");
		Multiplayer.MultiplayerPeer = null;
	}
}
