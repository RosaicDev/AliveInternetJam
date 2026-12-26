using Godot;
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

	[Export] private Node3D _camera;
 	
	public PhantomCamera3D PlayerCam { get; private set; }
	public bool ControlsEnabled { get; set; } = true;
	
	private Vector2 _prevMousePos;

	public override void _Ready()
	{
		base._Ready();
		Input.SetMouseMode(Input.MouseModeEnum.Visible);
		PlayerCam = _camera.AsPhantomCamera3D();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!ControlsEnabled) return;

		if (@event is InputEventMouseMotion mouseMotion && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			var currentRotation = PlayerCam.GetThirdPersonRotation();
			PlayerCam.SetThirdPersonRotation(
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

		if (@event.IsActionPressed("ZoomIn") && PlayerCam.SpringLength > MinZoom)
			PlayerCam.SpringLength -= ZoomSensitivity;
		
		if (@event.IsActionPressed("ZoomOut") && PlayerCam.SpringLength < MaxZoom)
			PlayerCam.SpringLength += ZoomSensitivity;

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
		Vector2 inputDir = ControlsEnabled ? Input.GetVector("Left", "Right", "Forward", "Backward") : Vector2.Zero;
		bool jump = ControlsEnabled && Input.IsActionJustPressed("Jump");
		Move(inputDir, PlayerCam.GetThirdPersonRotation().Y, jump, delta);
	}
}
