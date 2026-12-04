using Godot;
using System.Collections.Generic;

public partial class NetworkManager : Node
{
	public static NetworkManager Instance { get; private set; }

	[Export] public int Port = 8910;
	[Export] public int MaxPlayers = 8;

	public int RoomCode { get; private set; }
	public string LocalNickName { get; private set; }

	public Dictionary<long, string> Players { get; private set; } = new();

	public Dictionary<long, int> LastResults { get; private set; } = new();

	private int _expectedCode;
	private bool _isJoined = false;

	public override void _EnterTree() => Instance = this;

	public override void _Ready()
	{
		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
		Multiplayer.ServerDisconnected += OnServerDisconnected;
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
		LastResults.Clear();

		GD.Print($"[NetworkManager] Сервер запущен. Код: {RoomCode}, Хост: {hostNickName}");
		return RoomCode;
	}

	public void JoinServer(string ipAddress, int roomCode, string nickName)
	{
		_expectedCode = roomCode;
		LocalNickName = nickName;
		_isJoined = false;

		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateClient(ipAddress, Port);
		if (error != Error.Ok)
		{
			GD.PrintErr($"[NetworkManager] Не удалось инициировать подключение: {error}");
			EventBus.Instance.EmitSignal(EventBus.SignalName.JoinFailed, "Некорректный IP-адрес");
			return;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print($"[NetworkManager] Подключаемся к {ipAddress}:{Port} как '{nickName}'...");
	}

	private void OnConnectedToServer()
	{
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

			foreach (var player in Players)
				Rpc(nameof(SyncPlayerData), player.Key, player.Value);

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
		EventBus.Instance.EmitSignal(EventBus.SignalName.PlayersListUpdated);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	private void OnJoinSuccess()
	{
		_isJoined = true;
		GD.Print("[NetworkManager] Успешный вход в комнату!");
		EventBus.Instance.EmitSignal(EventBus.SignalName.JoinedRoom);
	}

	private void OnPeerConnected(long id) => GD.Print($"[NetworkManager] Пир подключился: {id}");

	private void OnPeerDisconnected(long id)
	{
		if (Players.ContainsKey(id))
		{
			Players.Remove(id);
			EventBus.Instance.EmitSignal(EventBus.SignalName.PlayersListUpdated);
			if (Multiplayer.IsServer())
				Rpc(nameof(RemovePlayerFromClients), id);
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
		EventBus.Instance.EmitSignal(EventBus.SignalName.JoinFailed, "Не удалось подключиться к серверу");
	}

	private void OnServerDisconnected()
	{
		Multiplayer.MultiplayerPeer = null;

		if (!_isJoined)
		{
			GD.PushWarning("[NetworkManager] Сервер отклонил подключение (неверный код комнаты).");
			EventBus.Instance.EmitSignal(EventBus.SignalName.JoinFailed, "Неверный код комнаты");
		}
		else
		{
			_isJoined = false;
			GD.Print("[NetworkManager] Соединение с сервером потеряно.");
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	public void ShowQuestion(int index, int total, string text, string[] answers, float duration)
	{
		EventBus.Instance.EmitSignal(
			EventBus.SignalName.QuestionReceived, index, total, text, answers, duration);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false)]
	public void SubmitAnswer(int answerId)
	{
		if (!Multiplayer.IsServer()) return;
		GameManager.Instance.HandleAnswer(Multiplayer.GetRemoteSenderId(), answerId);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void BroadcastAnswerResult(long peerId, int answerId, bool isCorrect, int correctAnswerId)
	{
		EventBus.Instance.EmitSignal(
			EventBus.SignalName.AnswerResult, peerId, answerId, isCorrect, correctAnswerId);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void BroadcastGameFinished()
	{
		EventBus.Instance.EmitSignal(EventBus.SignalName.GameFinished);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	public void RequestSceneChange(string scenePath)
	{
		EventBus.Instance.EmitSignal(EventBus.SignalName.SceneChangeRequested, scenePath);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	public void SetClientPause(bool paused)
	{
		EventBus.Instance.EmitSignal(EventBus.SignalName.PauseChanged, paused);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void BroadcastResults(long[] peerIds, int[] scores)
	{
		LastResults.Clear();
		for (int i = 0; i < peerIds.Length && i < scores.Length; i++)
			LastResults[peerIds[i]] = scores[i];

		EventBus.Instance.EmitSignal(EventBus.SignalName.ResultsReady);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false)]
	public void ReturnToMainClient()
	{
		EventBus.Instance.EmitSignal(
			EventBus.SignalName.SceneChangeRequested, "res://Scenes/Main.tscn");
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false)]
	public void NotifyPlayerLeft(long peerId)
	{
		if (!Multiplayer.IsServer()) return;
		GD.Print($"[NetworkManager] Игрок {peerId} вышел с экрана результатов");
	}
}
