using Godot;
using Godot.Collections;
using DialogueManagerRuntime;
using PhantomCamera;

public partial class Game : Node3D
{
	[Export] public Resource Dialogue;
	[Export] public string DialogueCue;
	[Export] private Node3D[] _dialogueNodes = [];

	[Export] private Player _player;
	[Export] private Camera3D _camera;
	[Export] private Node3D _joinCam;
	[Export] private DialogueBalloon _chat;
	[Export] private InteractComponent _robotFriend;
	[Export] private Resource _friendDialogue;
	[Export] private NpcBalloon _npcBalloon;
	[Export] private DuckFishing _duckFishing;

	public override void _Ready()
	{
		_player.ControlsEnabled = false;
		_camera.GlobalTransform = _joinCam.GlobalTransform;
		_joinCam.AsPhantomCamera3D().TweenCompleted += _joinCam.Hide;
		_player.PlayerCam.TweenCompleted += FinishIntro;
		_robotFriend.Interacted += TalkToFriend;
		_duckFishing.Pond.Interacted += PlayDuckFishing;
		_npcBalloon.Closed += () => SetPlaying(true);

		StartDialogue();
	}

	private void FinishIntro()
	{
		_player.PlayerCam.TweenCompleted -= FinishIntro;
		_player.ControlsEnabled = true;
	}

	private void SetPlaying(bool playing)
	{
		_player.ControlsEnabled = playing;
		_chat.Visible = playing;
	}

	private void TalkToFriend()
	{
		if (!_player.ControlsEnabled) return;
		SetPlaying(false);
		DialogueManager.ShowDialogueBalloonScene(_npcBalloon, _friendDialogue);
	}

	private async void PlayDuckFishing()
	{
		if (!_player.ControlsEnabled) return;
		SetPlaying(false);
		bool played = await _duckFishing.Play(_player);
		SetPlaying(true);
		if (played) StoryManager.Instance.Interact(_duckFishing.Name);
	}

	private void StartDialogue()
	{
		var nodes = new Dictionary();
		foreach (var node in _dialogueNodes)
		{
			if (node != null)
				nodes[node.Name.ToString()] = node;
		}

		DialogueManager.ShowDialogueBalloon(Dialogue, DialogueCue, [nodes]);
	}
}
