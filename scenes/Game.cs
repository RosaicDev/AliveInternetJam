using Godot;
using Godot.Collections;
using DialogueManagerRuntime;

public partial class Game : Node3D
{
	[Export] public Resource Dialogue;
	[Export] public string DialogueCue;
	[Export] private Node3D[] _dialogueNodes = [];

	public override void _Ready()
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
