using Godot;
using System;

[GlobalClass]
public partial class InteractComponent : Area3D
{
	[Export] private Area3D _range;
	
	public event Action Interacted;

	private bool _hovered;
	private bool _inRange;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		MouseEntered += () =>
		{
			_hovered = true;
			UpdateCursor();	
		};
		MouseExited += () =>
		{
			_hovered = false;
			UpdateCursor();
		};

		_range.BodyEntered += body =>
		{
			if (body is Player)
			{
				_inRange = true;
				UpdateCursor();
			}
		};

		_range.BodyExited += body =>
		{
			if (body is Player)
			{
				_inRange = false;
				UpdateCursor();
			}
		};

		InputEvent += (_, input, _, _, _) =>
		{
			if (input.IsActionPressed("Select") && _inRange && Input.MouseMode == Input.MouseModeEnum.Visible)
			{
				Interacted?.Invoke();
				StoryManager.Instance.Interact(Name);
			}
		};
	}

	private void UpdateCursor()
	{
		if (_inRange && _hovered)
			Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);
		else
			Input.SetDefaultCursorShape();
	}
}
