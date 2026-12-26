using Godot;
using Godot.Collections;
using System;

namespace DialogueManagerRuntime;

public partial class NpcBalloon : CanvasLayer
{
	[Export] private Label _speaker;
	[Export] private DialogueLabel _text;
	[Export] private Button _next;

	public event Action Closed;

	public async void Start(Resource dialogue, string cue, Array<Variant> extraGameStates)
	{
		while (true)
		{
			var line = await DialogueManager.GetNextDialogueLine(dialogue, cue, extraGameStates);
			if (line == null) break;

			_speaker.Text = line.Character;
			_text.DialogueLine = line;
			Show();

			await ToSignal(_next, Button.SignalName.Pressed);
			cue = line.NextId;
		}

		Hide();
		Closed?.Invoke();
	}
}
