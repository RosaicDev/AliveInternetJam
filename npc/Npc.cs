using Godot;

public partial class Npc : Robot
{
	private bool _jump;

	public void Jump()
	{
		_jump = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		Move(Vector3.Zero, _jump, delta);
		_jump = false;
	}
}
