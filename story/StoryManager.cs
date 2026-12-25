using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class StoryManager : Node
{
    public static StoryManager Instance { get; private set; }
    private readonly Dictionary<string, TaskCompletionSource> _arrivals = new();
    private readonly Dictionary<string, TaskCompletionSource> _interactions = new();

    public override void _Ready()
    {
        Instance = this;
    }

    private TaskCompletionSource GetInteraction(string id)
    {
        if (!_interactions.TryGetValue(id, out var interaction))
        {
            interaction = new TaskCompletionSource();
            _interactions.Add(id, interaction);
        }
        
        return interaction;
    }
    
    public Task WaitForInteraction(string id) => GetInteraction(id).Task;
    
    public bool IsInteractable(string id) => _interactions.ContainsKey(id);
    
    public void Interact(string id)
    {
        if (_interactions.Remove(id, out var interaction))
            interaction.TrySetResult();
    }

    private TaskCompletionSource GetArrival(string id)
    {
        if (!_arrivals.TryGetValue(id, out var arrival))
        {
            arrival = new TaskCompletionSource();
            _arrivals.Add(id, arrival);
        }

        return arrival;
    }

    public Task WaitForLocation(string id) => GetArrival(id).Task;

    public void Enter(string id) => GetArrival(id).TrySetResult();

    public void Leave(string id) => _arrivals.Remove(id);
}