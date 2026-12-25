using Godot;
using System;
using DialogueManagerRuntime;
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

	[Export] public float TurnSpeed = 6.0f;
	
	[Export] public float GroundAcceleration = 50.0f;
	[Export] public float AirAcceleration = 50.0f;

	[Export] private AnimationTree _animationTree;
	[Export] public float IdleThreshold = 0.05f;

	[Export] private Resource _dialogueResource;
	[Export] private string _dialogueCue;
 	
	public const float Speed = 5.0f;
	public const float JumpVelocity = 4.5f;

	private PhantomCamera3D _playerCam;
	private AnimationNodeStateMachinePlayback _animSm;
	
	private Vector2 _prevMousePos;

	public override void _Ready()
	{
		Input.SetMouseMode(Input.MouseModeEnum.Visible);
		_playerCam = GetNode<Node3D>("%PlayerCam").AsPhantomCamera3D();
		_animSm = (AnimationNodeStateMachinePlayback)_animationTree.Get("parameters/Ground/playback");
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
		Vector3 velocity = Velocity;

		// Add the gravity.
		if (!IsOnFloor())
		{
			velocity += GetGravity() * (float)delta;
		}

		// Handle Jump.
		if (Input.IsActionJustPressed("Jump") && IsOnFloor())
		{
			velocity.Y = JumpVelocity;
		}
		
		// Get direction of input
		Vector2 inputDir = Input.GetVector("Left", "Right", "Forward", "Backward");
		Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Rotated(Vector3.Up, _playerCam.GetThirdPersonRotation().Y);
		
		if (direction != Vector3.Zero)
		{
			float targetYaw = Mathf.Atan2(-direction.X, -direction.Z);
			float nextYaw = Mathf.RotateToward(
				Rotation.Y,
				targetYaw,
				TurnSpeed * (float)delta
			);
			Rotation = new Vector3(0, nextYaw, 0);
		}
		
		Vector3 targetVelocity = direction * Speed;
		Vector3 horizontalVelocity = new Vector3(velocity.X, 0.0f, velocity.Z);
		
		// move ground accel
		if (IsOnFloor())
		{
			horizontalVelocity = horizontalVelocity.MoveToward(
				targetVelocity,
				GroundAcceleration * (float)delta
			);
		} else if (direction != Vector3.Zero)
		{
			horizontalVelocity = horizontalVelocity.MoveToward(
				targetVelocity,
				AirAcceleration * (float)delta
			);
		}
		
		velocity.X = horizontalVelocity.X;
		velocity.Z = horizontalVelocity.Z;
		Velocity = velocity;
		bool wasOnFloor = IsOnFloor();
		MoveAndSlide();

		if (wasOnFloor && !IsOnFloor())
			_animationTree.Set("parameters/Jump/request", (int)AnimationNodeOneShot.OneShotRequest.Fire);

		Vector3 movement = GetRealVelocity();
		float speed = new Vector2(movement.X, movement.Z).Length();
		_animSm.Travel(speed > IdleThreshold ? "RunFast" : "Idle1");
	}
}
