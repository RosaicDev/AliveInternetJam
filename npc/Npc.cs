using Godot;
using System.Threading.Tasks;

public partial class Npc : Robot
{
	[Export] private NavigationAgent3D _agent;
	[Export] private NpcBehaviour _behaviour;
	[Export] private Node3D _pointsOfInterest;

	[Export] public float MouseSpeed = 5.0f;
	[Export] public float WaitDistance = 10.0f;
	[Export] public float ResumeDistance = 6.0f;
	[Export] public float GreetingDistance = 2.0f;

	[ExportGroup("Behaviour")]
	[Export] public bool Roaming = true;
	[Export(PropertyHint.Range, "0,1,0.01")] public float Energy = 0.5f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float VisitChance = 0.8f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float FollowChance = 0.5f;
	[Export] public float MinIdleTime = 1.0f;
	[Export] public float MaxIdleTime = 4.0f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float JumpChance = 0.35f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float FidgetChance = 0.2f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float SocialChance = 0.4f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float DanceChance = 0.35f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float DistractionChance = 0.15f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float AfkChance = 0.05f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float SitChance = 0.5f;

	internal Node3D PointsOfInterest => _pointsOfInterest;
	internal NpcBehaviour Behaviour => _behaviour;
	internal float RestScale => Mathf.Lerp(1.25f, 0.1f, Energy);
	internal bool Moving { get; private set; }
	internal Vector2 InputDir;

	private float _cameraRotation;
	private float _look;
	private float _lookOffset;
	private float _keyTimer;
	private float _tapTimer;
	private float _followDelay;
	private bool _jump;
	private Node3D _target;
	private Node3D _lookAt;
	private Node3D _follower;
	private bool _waiting;
	private TaskCompletionSource<bool> _arrival;
	private Vector3 _lastPosition;
	private float _stuckTime;

	public override void _Ready()
	{
		base._Ready();
		_cameraRotation = Rotation.Y;

		InputEvent += (_, input, _, _, _) =>
		{
			if (!input.IsActionPressed("Select") || Input.MouseMode != Input.MouseModeEnum.Visible) return;
			if (!StoryManager.Instance.IsInteractable(Name)) return;

			foreach (var body in _behaviour.GetOverlappingBodies())
			{
				if (body is Player)
					StoryManager.Instance.Interact(Name);
			}
		};
	}

	public override void _ExitTree()
	{
		_behaviour.Reset(this);
		_arrival?.TrySetResult(false);
	}

	public void Join()
	{
		ProcessMode = ProcessModeEnum.Inherit;
		Show();
	}

	public void Leave()
	{
		Stop();
		Velocity = Vector3.Zero;
		Hide();
		ProcessMode = ProcessModeEnum.Disabled;
	}

	public void Jump()
	{
		_jump = true;
	}

	public void Roam()
	{
		Stop();
		Roaming = true;
	}

	public void Stop()
	{
		Roaming = false;
		if (Emoting) StopEmote();
		_behaviour.Reset(this);
		_jump = false;
		Halt();
	}

	public void Face(Node3D target)
	{
		Stop();
		_lookAt = target;
	}

	public async Task Greet(Node3D player)
	{
		bool waved = false;
		while (IsInsideTree() && CanProcess())
		{
			Vector3 offset = player.GlobalPosition - GlobalPosition;
			offset.Y = 0;
			if (offset.Length() > GreetingDistance + 0.5f)
			{
				await MoveTo(player);
				continue;
			}

			if (Velocity.Length() > IdleThreshold || InputDir != Vector2.Zero || -GlobalBasis.Z.Dot(offset.Normalized()) < 0.9f)
			{
				if (_lookAt != player) Face(player);
				await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
				continue;
			}

			Halt();
			if (waved) break;
			await Wave();
			waved = true;
		}

		if (IsInsideTree() && CanProcess() && GD.Randf() < FollowChance)
		{
			_lookAt = player;
			_followDelay = (float)GD.RandRange(MinIdleTime, MaxIdleTime);
		}
	}

	private void StepTowards(Vector3 direction)
	{
		_cameraRotation = Mathf.Atan2(-direction.X, -direction.Z);
		InputDir = Vector2.Up;
	}

	private void FollowPlayer(float delta)
	{
		_followDelay -= delta;
		if (_followDelay > 0) return;

		Vector3 offset = _lookAt.GlobalPosition - GlobalPosition;
		offset.Y = 0;
		Halt();
		if (offset.Length() > GreetingDistance + 1)
			RunTo(GlobalPosition + offset.LimitLength(GreetingDistance));
	}

	internal void AdjustFacing(Vector3 offset, float delta)
	{
		_tapTimer -= delta;
		if (_tapTimer > 0 || !IsOnFloor() || _jump) return;
		if (InputDir != Vector2.Zero)
		{
			InputDir = Vector2.Zero;
			_tapTimer = (float)GD.RandRange(0.1, 0.25);
			return;
		}

		if (offset.X == 0 && offset.Z == 0) return;
		float yaw = Mathf.Atan2(-offset.X, -offset.Z);
		float angle = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, yaw));
		if (angle < 0.4f) return;

		Vector3 local = offset.Rotated(Vector3.Up, -_cameraRotation);
		InputDir = new Vector2(local.X, local.Z).Normalized().Round();
		if (InputDir == Vector2.Up || angle < 0.6f) StepTowards(offset);

		_tapTimer = (float)GD.RandRange(0.06, 0.13);
	}

	public Task<bool> MoveTo(Node3D target)
	{
		Stop();
		if (!CanProcess()) return Task.FromResult(false);

		RunTo(target.GlobalPosition, target);
		_arrival = new TaskCompletionSource<bool>();
		return _arrival.Task;
	}

	public Task<bool> LeadTo(Node3D destination, Node3D player)
	{
		var arrival = MoveTo(destination);
		_follower = player;
		_agent.TargetDesiredDistance = 1.25f;
		return arrival;
	}

	internal void RunTo(Vector3 position, Node3D target = null, Npc companion = null)
	{
		_target = target;
		_follower = companion;
		_agent.TargetDesiredDistance = target is Robot ? GreetingDistance : 0.6f;
		_agent.TargetPosition = position;
		_lastPosition = GlobalPosition;
		_stuckTime = 0;
		_keyTimer = 0;
		InputDir = Vector2.Zero;
		Moving = true;
	}

	internal void Halt(bool arrived = false)
	{
		Moving = false;
		InputDir = Vector2.Zero;
		_tapTimer = 0;
		_followDelay = 0;
		_look = 0;
		_lookOffset = 0;
		_lookAt = null;
		_target = null;
		_follower = null;
		_waiting = false;
		var arrival = _arrival;
		_arrival = null;
		arrival?.TrySetResult(arrived);
	}

	private bool WaitForFollower()
	{
		if (!IsInstanceValid(_follower)) return false;
		if (_follower is Npc companion && !companion.Roaming) return false;

		Vector3 follower = _follower.GlobalPosition;
		Vector3 goal = _agent.TargetPosition;
		if (follower.DistanceTo(goal) < GlobalPosition.DistanceTo(goal)) return false;

		float distance = _waiting ? ResumeDistance : WaitDistance;
		_waiting = GlobalPosition.DistanceTo(follower) > distance;
		return _waiting;
	}

	private void ChangeKeys()
	{
		if (InputDir.Y == 0)
			InputDir.Y = -1;
		else if (InputDir.X == 0)
		{
			if (GD.Randf() < Energy)
				InputDir.X = GD.Randf() < 0.5f ? -1 : 1;
		}
		else if (GD.Randf() < Energy * 0.4f)
			InputDir.Y = 0;
		else
			InputDir.X = 0;

		_keyTimer = InputDir.X == 0
			? (float)GD.RandRange(0.5, 1.4) * (2 - Energy)
			: (float)GD.RandRange(0.25, 0.7);
		_lookOffset = Vector2.Up.AngleTo(InputDir) + (float)GD.RandRange(-0.25, 0.25);
	}

	private void Navigate(float delta)
	{
		if (WaitForFollower())
		{
			InputDir = Vector2.Zero;
			_stuckTime = 0;
			return;
		}

		if (_target != null)
		{
			if (!IsInstanceValid(_target) || _target is Robot { Visible: false })
			{
				Halt();
				return;
			}
			if (_target.GlobalPosition.DistanceTo(_agent.TargetPosition) > 0.5f)
				_agent.TargetPosition = _target.GlobalPosition;
		}

		Vector3 direction = _agent.GetNextPathPosition() - GlobalPosition;
		if (_agent.IsNavigationFinished())
		{
			Halt(_agent.IsTargetReached());
			return;
		}

		_stuckTime += delta;
		if (GlobalPosition.DistanceTo(_lastPosition) > 0.5f)
		{
			_lastPosition = GlobalPosition;
			_stuckTime = 0;
		}
		if (_stuckTime > 1.5f)
		{
			Halt();
			return;
		}
		if (_stuckTime > 0.65f)
		{
			InputDir = Vector2.Right;
			_keyTimer = 0;
			return;
		}

		if ((!Roaming && _target is not Player) || _agent.DistanceToTarget() < 2.0f)
		{
			StepTowards(direction);
			return;
		}

		_keyTimer -= delta;
		if (_keyTimer <= 0 || InputDir == Vector2.Zero)
			ChangeKeys();

		if (InputDir.Y == 0) return;

		_look = Mathf.MoveToward(_look, _lookOffset, MouseSpeed * delta);
		_cameraRotation = Mathf.Atan2(-direction.X, -direction.Z) + _look;
	}

	public override void _PhysicsProcess(double delta)
	{
		bool ready = NavigationServer3D.MapGetIterationId(GetWorld3D().NavigationMap) > 0;
		if (Roaming && ready)
			_behaviour.Update(this, (float)delta);

		if (Moving && ready)
			Navigate((float)delta);
		else if (_lookAt != null)
		{
			if (!IsInstanceValid(_lookAt)) Halt();
			else if (_followDelay > 0) FollowPlayer((float)delta);
			else AdjustFacing(_lookAt.GlobalPosition - GlobalPosition, (float)delta);
		}

		if (InputDir != Vector2.Zero && Dancing) StopEmote();
		Move(InputDir, _cameraRotation, _jump, delta);
		_jump = false;
	}
}
