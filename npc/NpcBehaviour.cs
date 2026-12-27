using Godot;

public partial class NpcBehaviour : Area3D
{
	[Export] public float WanderDistance = 14.0f;
	[Export] public float MinGroupStay = 15.0f;
	[Export] public float MaxGroupStay = 40.0f;

	private float _timer;
	private float _afkTime;
	private int _jumps;
	private float _jumpDelay;
	private Npc _greeting;
	private PointOfInterest _place;
	private PointOfInterest _lastPlace;
	private Vector3 _spot;
	private float _travelTime;
	private float _stay;
	private float _elapsed;
	private bool _inGroup;

	public override void _Ready()
	{
		_timer = (float)GD.RandRange(0.5, 6.0);
	}

	public void Reset(Npc npc)
	{
		if (IsInstanceValid(_place))
		{
			_place.Leave(npc);
			_lastPlace = _place;
		}

		_place = null;
		_greeting = null;
		_timer = 0;
		_afkTime = 0;
		_jumps = 0;
		_jumpDelay = 0;
		_elapsed = 0;
		_travelTime = 0;
		_inGroup = false;
	}

	public void Update(Npc npc, float delta)
	{
		_timer -= delta;
		if (_afkTime > 0)
		{
			_afkTime -= delta;
			if (_afkTime <= 0 && npc.Emoting) npc.StopEmote();
		}
		if (npc.Emoting && !npc.Dancing) return;

		_jumpDelay -= delta;
		if (!npc.Moving || npc.InputDir == Vector2.Zero)
			_jumps = 0;
		else if (_jumps > 0 && _jumpDelay <= 0 && npc.IsOnFloor() && npc.GetRealVelocity().Length() > 1.0f)
		{
			npc.Jump();
			_jumps--;
			_jumpDelay = 0.2f;
		}

		if (_place != null)
		{
			Visit(npc, delta);
			return;
		}

		if (_timer > 0) return;
		if (!npc.Moving && npc.InputDir != Vector2.Zero)
		{
			npc.InputDir = Vector2.Zero;
			_timer = IdleTime(npc);
			return;
		}

		if (_afkTime > 0)
		{
			Fidget(npc);
			return;
		}

		if (npc.Moving && GD.Randf() >= npc.DistractionChance)
		{
			_timer = (float)GD.RandRange(1.0, 2.5);
			return;
		}

		npc.Halt();
		ChooseAction(npc);
	}

	private float IdleTime(Npc npc)
	{
		if (_afkTime > 0) return GD.RandRange(12, 25);
		return (float)GD.RandRange(npc.MinIdleTime, npc.MaxIdleTime) * npc.RestScale;
	}

	private void Fidget(Npc npc)
	{
		npc.InputDir = GD.Randf() < 0.5f ? Vector2.Left : Vector2.Right;
		_timer = (float)GD.RandRange(0.15, 0.25);
	}

	private void PlanJumps(Npc npc)
	{
		if (GD.Randf() >= npc.JumpChance) return;

		_jumps = GD.RandRange(1, 3);
		_jumpDelay = (float)GD.RandRange(0.25, 1.2);
	}

	private void ChooseAction(Npc npc)
	{
		if (GD.Randf() < npc.AfkChance || (npc.Energy < 0.25f && GD.Randf() > npc.Energy))
		{
			_jumps = 0;
			_afkTime = GD.RandRange(30, 90);
			_timer = IdleTime(npc);
			if (!npc.Dancing && npc.IsOnFloor() && GD.Randf() < npc.SitChance)
				npc.Emote("Sit");
			return;
		}

		if (GD.Randf() < npc.VisitChance && ChoosePlace(npc)) return;

		if (GD.Randf() < npc.FidgetChance)
		{
			Fidget(npc);
			return;
		}

		if (GD.Randf() < npc.Energy)
		{
			float x = (float)GD.RandRange(-WanderDistance, WanderDistance);
			float z = (float)GD.RandRange(-WanderDistance, WanderDistance);
			var target = GlobalPosition + new Vector3(x, 0, z);
			npc.RunTo(NavigationServer3D.MapGetClosestPoint(GetWorld3D().NavigationMap, target));
			PlanJumps(npc);
			_timer = 1;
		}
		else
			_timer = IdleTime(npc);
	}

	internal bool ChoosePlace(Npc npc)
	{
		if (npc.PointsOfInterest == null) return false;

		bool social = GD.Randf() < npc.SocialChance;
		PointOfInterest choice = null;
		float best = 0;
		foreach (var child in npc.PointsOfInterest.GetChildren())
		{
			if (child is not PointOfInterest point || point == _lastPlace) continue;
			if (point.Count >= point.Capacity || point.Interest <= 0) continue;

			float distance = GlobalPosition.DistanceTo(point.GlobalPosition);
			float score = GD.Randf() * point.Interest;
			if (distance < 28) score *= 2;
			if (social && point.Count > 0) score *= 2;
			if (!social && point.Count == 0) score *= 2;
			if (_lastPlace == null && distance < 5) score += 5;
			if (score <= best) continue;

			best = score;
			choice = point;
		}

		if (choice == null) return false;

		Npc friend = null;
		if (social && choice.Count + 2 <= choice.Capacity)
			friend = Invite(npc);

		StartVisit(npc, choice, friend);
		if (friend != null)
			friend.Behaviour.StartVisit(friend, choice);
		return true;
	}

	private Npc Invite(Npc npc)
	{
		var bodies = GetOverlappingBodies();
		bodies.Shuffle();
		foreach (var body in bodies)
		{
			if (body is not Npc other || other == npc || !other.Roaming || !other.Visible) continue;
			var behaviour = other.Behaviour;
			if (other.Moving || other.Emoting || behaviour._greeting != null || behaviour._afkTime > 0) continue;
			if (behaviour._place != null && behaviour._elapsed < behaviour._place.MinStay * other.RestScale) continue;
			if (GD.Randf() < other.FollowChance) return other;
		}
		return null;
	}

	private void StartVisit(Npc npc, PointOfInterest place, Npc friend = null)
	{
		npc.Halt();
		Reset(npc);
		if (!place.TryReserve(npc, out _spot)) return;

		_place = place;
		_stay = (float)GD.RandRange(place.MinStay, place.MaxStay) * npc.RestScale;
		npc.RunTo(_spot, companion: friend);
		PlanJumps(npc);
	}

	private void Visit(Npc npc, float delta)
	{
		if (npc.Moving)
		{
			_travelTime += delta;
			if (_travelTime > 22) npc.Halt();
			return;
		}

		if (GlobalPosition.DistanceTo(_spot) > 1.6f && npc.IsOnFloor())
		{
			npc.Halt();
			Reset(npc);
			_timer = 1;
			return;
		}

		if (_elapsed == 0 && (!npc.IsOnFloor() || npc.GetRealVelocity().Length() > 0.2f)) return;

		_elapsed += delta;
		if (_greeting != null)
		{
			Greet(npc, delta);
			return;
		}

		if (_elapsed >= _stay)
		{
			Reset(npc);
			ChooseAction(npc);
			return;
		}

		if (_timer <= 0)
			HangOut(npc);
	}

	private void HangOut(Npc npc)
	{
		_timer = (float)GD.RandRange(2.0, 5.0);
		var company = _place.GetCompany(npc);
		if (company != null && !_inGroup && company.Behaviour._greeting == null)
		{
			_inGroup = true;
			_stay = Mathf.Max(_stay, (float)GD.RandRange(MinGroupStay, MaxGroupStay) * npc.RestScale);
			if (npc.Dancing) return;

			float danceChance = company.Dancing ? npc.FollowChance : npc.DanceChance;
			if (GD.Randf() < danceChance)
				npc.Emote("Dance");
			else if (GD.Randf() < npc.SocialChance)
			{
				_greeting = company;
				_timer = (float)GD.RandRange(0.35, 0.9);
			}
			return;
		}

		if (_elapsed <= 4) return;
		if (GD.Randf() < npc.FidgetChance && _place.TryReserve(npc, out var nextSpot))
		{
			_spot = nextSpot;
			_travelTime = 0;
			npc.RunTo(_spot);
		}
		else if (!npc.Dancing && npc.IsOnFloor() && GD.Randf() < npc.DanceChance * 0.15f)
			npc.Emote("Dance");
	}

	private void Greet(Npc npc, float delta)
	{
		if (!IsInstanceValid(_greeting) || _greeting.Moving || _greeting.Behaviour._place != _place || !OverlapsBody(_greeting))
		{
			npc.Halt();
			_greeting = null;
			return;
		}

		Vector3 offset = _greeting.GlobalPosition - npc.GlobalPosition;
		offset.Y = 0;
		if (_timer > 0 && offset.Length() > 1.5f)
		{
			npc.AdjustFacing(offset, delta);
			return;
		}

		npc.Halt();
		if (npc.Velocity.Length() > npc.IdleThreshold) return;
		_greeting = null;
		if (!npc.IsOnFloor() || -npc.GlobalBasis.Z.Dot(offset.Normalized()) < 0.7f) return;
		if (GD.Randf() < npc.JumpChance) npc.Jump();
		else npc.Emote("Wave");
	}
}
