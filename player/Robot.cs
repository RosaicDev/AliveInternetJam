using Godot;
using System.Threading.Tasks;

public partial class Robot : CharacterBody3D
{
	[Export] public float TurnSpeed = 6.0f;

	[Export] public float GroundAcceleration = 50.0f;
	[Export] public float AirAcceleration = 50.0f;

	[Export] private AnimationTree _animationTree;
	[Export] public float IdleThreshold = 0.05f;

	public const float Speed = 5.0f;
	public const float JumpVelocity = 6.3f;

	private AnimationNodeStateMachinePlayback _animSm;
	private AnimationNodeStateMachinePlayback _emotes;

	internal bool Emoting => _animationTree.Get("parameters/Emote/active").AsBool();
	internal bool Dancing => Emoting && _emotes.GetCurrentNode() == "Dance";

	public override void _Ready()
	{
		_animSm = (AnimationNodeStateMachinePlayback)_animationTree.Get("parameters/Ground/playback");
		_emotes = (AnimationNodeStateMachinePlayback)_animationTree.Get("parameters/Emotes/playback");
	}

	internal void Emote(string name)
	{
		_emotes.Start(name);
		_animationTree.Set("parameters/Emote/request", (int)AnimationNodeOneShot.OneShotRequest.Fire);
	}

	protected async Task Wave()
	{
		Emote("Wave");
		await ToSignal(_emotes, AnimationNodeStateMachinePlayback.SignalName.StateFinished);
	}

	internal void StopEmote()
	{
		_animationTree.Set("parameters/Emote/request", (int)AnimationNodeOneShot.OneShotRequest.FadeOut);
	}

	private void Turn(Vector3 direction, double delta)
	{
		if (direction == Vector3.Zero) return;

		float targetYaw = Mathf.Atan2(-direction.X, -direction.Z);
		float nextYaw = Mathf.RotateToward(
			Rotation.Y,
			targetYaw,
			TurnSpeed * (float)delta
		);
		Rotation = new Vector3(0, nextYaw, 0);
	}

	protected void Move(Vector2 inputDir, float cameraRotation, bool jump, double delta)
	{
		inputDir = inputDir.LimitLength();
		Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y).Rotated(Vector3.Up, cameraRotation);
		Vector3 velocity = Velocity;

		// Add the gravity.
		if (!IsOnFloor())
		{
			velocity += GetGravity() * 1.5f * (float)delta;
		}

		// Handle Jump.
		if (jump && IsOnFloor())
		{
			velocity.Y = JumpVelocity;
		}

		Turn(direction, delta);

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
