using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class UIResults : Control
{
	public Label FirstPlace { get; set; }
	public Label SecondPlace { get; set; }
	public Label ThirdPlace { get; set; }
	public VBoxContainer PlayersStats { get; set; }
	public Button ExitBtn { get; set; }

	public override void _Ready()
	{
		FirstPlace = GetNodeOrNull<Label>("%FirstPlace");
		SecondPlace = GetNodeOrNull<Label>("%SecondPlace");
		ThirdPlace = GetNodeOrNull<Label>("%ThirdPlace");
		PlayersStats = GetNodeOrNull<VBoxContainer>("%PlayersStats");
		ExitBtn = GetNodeOrNull<Button>("%Exit");

		bool isHost = Multiplayer.IsServer();

		if (ExitBtn != null)
		{
			ExitBtn.Text = isHost ? "Завершить" : "Выйти";
			ExitBtn.Pressed += OnExitPressed;
		}

		EventBus.Instance.ResultsReady += RefreshUI;
		RefreshUI();
	}

	public override void _ExitTree()
	{
		if (EventBus.Instance != null)
			EventBus.Instance.ResultsReady -= RefreshUI;
	}

	private void OnExitPressed()
	{
		if (Multiplayer.IsServer())
		{
			GameManager.Instance.ReturnAllToMain();
		}
		else
		{
			NetworkManager.Instance.RpcId(1,
				nameof(NetworkManager.NotifyPlayerLeft),
				Multiplayer.GetUniqueId());

			EventBus.Instance.EmitSignal(
				EventBus.SignalName.SceneChangeRequested, "res://Scenes/Main.tscn");
		}
	}

	private void RefreshUI()
	{
		var results = NetworkManager.Instance.LastResults;
		if (results == null || results.Count == 0)
		{
			GD.Print("[UIResults] Нет результатов.");
			return;
		}

		var sorted = results
			.OrderByDescending(kv => kv.Value)
			.ThenBy(kv => NetworkManager.Instance.Players.TryGetValue(kv.Key, out var n) ? n : kv.Key.ToString())
			.ToList();

		// Топ-3
		SetPlaceLabel(FirstPlace, sorted, 0);
		SetPlaceLabel(SecondPlace, sorted, 1);
		SetPlaceLabel(ThirdPlace, sorted, 2);

		// Полный список
		if (PlayersStats == null) return;
		foreach (Node child in PlayersStats.GetChildren())
			child.QueueFree();

		int rank = 1;
		foreach (var kv in sorted)
		{
			string name = NetworkManager.Instance.Players.TryGetValue(kv.Key, out var n)
				? n
				: $"ID {kv.Key}";

			var lbl = new Label { Text = $"{rank}. {name} — {kv.Value} очков" };
			PlayersStats.AddChild(lbl);
			rank++;
		}
	}

	private void SetPlaceLabel(Label label, List<KeyValuePair<long, int>> sorted, int index)
	{
		if (label == null) return;

		if (index >= sorted.Count)
		{
			label.Text = "—";
			return;
		}

		var kv = sorted[index];
		string name = NetworkManager.Instance.Players.TryGetValue(kv.Key, out var n)
			? n
			: $"ID {kv.Key}";

		label.Text = $"{name} — {kv.Value}";
	}
}