using Godot;
using System;
using DialogueManagerRuntime;

public partial class Game : Node3D
{
	[Export] public Resource Dialogue;
	[Export] public string DialogueCue;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		DialogueManager.ShowDialogueBalloon(Dialogue, DialogueCue);
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
