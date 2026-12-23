using Godot;

[GlobalClass]
public partial class StoryTrigger : Area3D
{
    public override void _Ready()
    {
        BodyEntered += _onBodyEntered;
        BodyExited += _onBodyExited;
    }

    private void _onBodyEntered(Node3D body)
    {
        if (body is Player)
            StoryManager.Instance.Enter(Name);
    }

    private void _onBodyExited(Node3D body)
    {
        if (body is Player)
            StoryManager.Instance.Leave(Name);
    }
}