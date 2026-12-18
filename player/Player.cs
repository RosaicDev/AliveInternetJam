using Godot;
using PhantomCamera;

public partial class Player : CharacterBody3D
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
	
	public const float Speed = 5.0f;
	public const float JumpVelocity = 4.5f;

	[ExportGroup("Movement")]
	[Export(PropertyHint.Range, "0, 100, 0.5")]
	public float GroundAcceleration = 50.0f;

	[Export(PropertyHint.Range, "0, 100, 0.5")]
	public float AirAcceleration = 18.0f;

	[Export(PropertyHint.Range, "0, 30, 0.1")]
	public float TurnSpeed = 15.0f;

	private PhantomCamera3D _playerCam;
	
	private Vector2 _prevMousePos;

	public override void _Ready()
	{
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
					currentRotation.Z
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
		float dt = (float)delta;
		bool grounded = IsOnFloor();
		bool jumping = grounded && Input.IsActionJustPressed("Jump");
		Vector3 velocity = Velocity;

		if (jumping)
			velocity.Y = JumpVelocity;
		else if (!grounded)
			velocity += GetGravity() * dt;

		Vector2 inputDir = Input.GetVector("Left", "Right", "Forward", "Backward");
		float cameraYaw = _playerCam.GetThirdPersonRotation().Y;
		Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Rotated(Vector3.Up, cameraYaw);
		Vector3 targetVelocity = direction * Speed;
		Vector3 horizontal = new Vector3(velocity.X, 0, velocity.Z);
		
		if (grounded && !jumping)
			horizontal = horizontal.MoveToward(targetVelocity, GroundAcceleration * dt);
		else if (!inputDir.IsZeroApprox())
			horizontal = horizontal.MoveToward(targetVelocity, AirAcceleration * dt);
		
		if (!horizontal.IsZeroApprox())
		{
			float targetYaw = Mathf.Atan2(-horizontal.X, -horizontal.Z);
			float yaw = Mathf.RotateToward(GlobalRotation.Y, targetYaw, TurnSpeed * dt);
			GlobalRotation = new Vector3(0, yaw, 0);
		}

		Velocity = new Vector3(horizontal.X, velocity.Y, horizontal.Z);
		MoveAndSlide();
	}
}
