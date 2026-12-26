using Godot;
using System;
using DialogueManagerRuntime;
using PhantomCamera;

public partial class Player : Robot
{
	[Export] public float MouseSensitivity = 0.001f;

	[Export(PropertyHint.Range, "-90.0, 0.0, 0.1,radians")]
	public float MinVerticalRange;
	
	[Export(PropertyHint.Range, "0, 90.0, 0.1,radians")]
	public float MaxVerticalRange;

	[Export] public float ZoomSensitivity = 0.5f;

	[Export(PropertyHint.Range, "0, 20, 1")]
	public float MaxZoom;

	[Export(PropertyHint.Range, "0, 20, 1")]
	public float MinZoom;

	[Export] private Resource _dialogueResource;
	[Export] private string _dialogueCue;
 	
	private PhantomCamera3D _playerCam;
	
	private Vector2 _prevMousePos;

	public override void _Ready()
	{
		base._Ready();
		Input.SetMouseMode(Input.MouseModeEnum.Visible);
		_playerCam = GetNode<Node3D>("%PlayerCam").AsPhantomCamera3D();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseMotion mouseMotion && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			var currentRotation = _playerCam.GetThirdPersonRotation();
			_playerCam.SetThirdPersonRotation(
				new Vector3(
					Mathf.Clamp(
						currentRotation.X - mouseMotion.Relative.Y * MouseSensitivity,
						MinVerticalRange,
						MaxVerticalRange
					),
					currentRotation.Y - mouseMotion.Relative.X * MouseSensitivity,
					Rotation.Z
				)
			);
		}

		if (@event.IsActionPressed("ZoomIn") && _playerCam.SpringLength > MinZoom)
			_playerCam.SpringLength -= ZoomSensitivity;
		
		if (@event.IsActionPressed("ZoomOut") && _playerCam.SpringLength < MaxZoom)
			_playerCam.SpringLength += ZoomSensitivity;

		if (@event.IsActionPressed("ToggleCamera"))
		{
			_prevMousePos = GetViewport().GetMousePosition();
			Input.SetMouseMode(Input.MouseModeEnum.Captured);
		}
		else if (@event.IsActionReleased("ToggleCamera"))
		{
			Input.SetMouseMode(Input.MouseModeEnum.Visible);
			GetViewport().WarpMouse(_prevMousePos);
			GetViewport().WarpMouse(_prevMousePos);
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Get direction of input
		Vector2 inputDir = Input.GetVector("Left", "Right", "Forward", "Backward");
		Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Rotated(Vector3.Up, _playerCam.GetThirdPersonRotation().Y);

		Move(direction, Input.IsActionJustPressed("Jump"), delta);
	}
}
