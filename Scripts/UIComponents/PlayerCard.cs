using Godot;

[GlobalClass]
public partial class PlayerCard : Panel
{
	private Label CardName { get; set; }
	public override void _Ready()
	{
		CardName = GetNodeOrNull<Label>("%Name");
	}

	public void SetName(string name)
	{
		CardName.Text = name;
	}
}
