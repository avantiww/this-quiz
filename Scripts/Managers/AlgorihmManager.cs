using Godot;

public partial class AlgorihmManager : Node
{
	public static AlgorihmManager Instance { get; private set; }

	public override void _EnterTree()
	{
		Instance = this;
	}

	public int GenerateCode()
	{
		int code = GD.RandRange(100000, 999999);

		return code;
	}
}
