using Godot;
using System;

[GlobalClass]
public partial class Duck : PathFollow3D
{
	[Export] public float Speed = 1.0f;
	[Export] private Area3D _area;
	[Export] private AnimationPlayer _animationPlayer;

	public event Action Grabbed;

	public override void _Ready()
	{
		_area.InputEvent += (_, input, _, _, _) =>
		{
			if (!_area.InputRayPickable || !input.IsActionPressed("Select")) return;

			_area.InputRayPickable = false;
			Hide();
			Grabbed?.Invoke();
		};
	}

	public override void _PhysicsProcess(double delta)
	{
		Progress += Speed * (float)delta;
	}

	public void SetBobbing(bool bobbing)
	{
		Show();
		_area.InputRayPickable = bobbing;
		_animationPlayer.Play(bobbing ? "Bob" : "RESET");
	}
}
