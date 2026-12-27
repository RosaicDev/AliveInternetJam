using Godot;
using Godot.Collections;
using System.Linq;
using System.Threading.Tasks;

[GlobalClass]
public partial class DuckFishing : Node3D
{
	[Export] public InteractComponent Pond;
	[Export] private Marker3D _playerSpot;
	[Export] private Camera3D _camera;
	[Export] private Array<Duck> _ducks;
	[Export] private Timer _round;
	[Export] private Timer _bobTimer;

	[ExportGroup("Players")]
	[Export] private Npc _x;
	[Export] private Array<Npc> _visitors = [];
	[Export] private Area3D _range;
	[Export] private Marker3D _visitorSpot;
	[Export] private Timer _visitTimer;
	[Export] private Timer _grabTimer;
	[Export(PropertyHint.Range, "0,1,0.01")] public float GrabChance = 0.65f;

	[ExportGroup("UI")]
	[Export] private Control _waiting;
	[Export] private Button _leave;
	[Export] private Control _scoreboard;
	[Export] private Label _instructions;
	[Export] private Label _time;
	[Export] private Label _score;
	[Export] private Label _opponentScore;

	private Player _player;
	private Npc _visitor;
	private Duck _duck;
	private int _caught;
	private int _opponentCaught;

	private bool XReady => StoryManager.Instance.IsInteractable(Name) && _x.IsVisibleInTree() && _range.OverlapsBody(_x);

	public override void _Ready()
	{
		_visitTimer.Timeout += Visit;
		_grabTimer.Timeout += NpcGrab;
		_leave.Pressed += _waiting.Hide;
		_bobTimer.Timeout += NextDuck;
		foreach (var duck in _ducks)
			duck.Grabbed += Grab;
	}

	public override void _Process(double delta)
	{
		if (!_round.IsStopped())
			_time.Text = $"{Mathf.CeilToInt(_round.TimeLeft)}s";
	}

	private async void Visit()
	{
		if (_visitor != null)
		{
			_visitor.Roam();
			_visitor.Behaviour.ChoosePlace(_visitor);
			_visitor = null;
			return;
		}

		if (_scoreboard.Visible) return;

		var npc = _visitors.Where(n => n.Roaming && n.IsVisibleInTree() && !n.Emoting)
			.MinBy(n => n.GlobalPosition.DistanceSquaredTo(_visitorSpot.GlobalPosition));
		if (npc == null) return;

		_visitTimer.Stop();
		bool arrived = await npc.MoveTo(_visitorSpot);
		if (!_visitTimer.IsInsideTree()) return;

		if (arrived)
		{
			_visitor = npc;
			npc.Face(this);
		}
		else
			npc.Roam();
		_visitTimer.Start();
	}

	public async Task<bool> Play(Player player)
	{
		Pond.InputRayPickable = false;
		_player = player;
		_player.Velocity = Vector3.Zero;
		_player.GlobalTransform = _playerSpot.GlobalTransform;
		_camera.MakeCurrent();
		_waiting.Show();

		while (_waiting.Visible && !XReady)
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

		bool played = _waiting.Visible;
		if (played)
		{
			_waiting.Hide();
			await PlayRound();
		}

		_camera.ClearCurrent();
		Pond.InputRayPickable = true;
		return played;
	}

	private async Task PlayRound()
	{
		_caught = 0;
		_opponentCaught = 0;
		UpdateScore();
		_instructions.Text = "Click the bobbing duck";
		_scoreboard.Show();
		_round.Start();
		_bobTimer.Start();
		NextDuck();

		await ToSignal(_round, Timer.SignalName.Timeout);
		_bobTimer.Stop();
		_duck.SetBobbing(false);
		_time.Text = "0s";
		if (_caught == _opponentCaught)
			_instructions.Text = "Draw!";
		else
			_instructions.Text = _caught > _opponentCaught ? "You win!" : $"{_x.Name} wins!";

		await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
		_scoreboard.Hide();
	}

	private void NextDuck()
	{
		_duck?.SetBobbing(false);
		_duck = _ducks.PickRandom();
		_duck.SetBobbing(true);
	}

	private void Grab()
	{
		_player.Emote("Grab");
		_caught++;
		UpdateScore();
	}

	private void NpcGrab()
	{
		if (_round.IsStopped())
		{
			if (_visitor != null && GD.Randf() < GrabChance)
				_visitor.Emote("Grab");
			return;
		}

		if (GD.Randf() >= GrabChance) return;
		_x.Emote("Grab");
		_opponentCaught++;
		UpdateScore();
	}

	private void UpdateScore()
	{
		_score.Text = $"Player: {_caught}";
		_opponentScore.Text = $"{_x.Name}: {_opponentCaught}";
	}
}
