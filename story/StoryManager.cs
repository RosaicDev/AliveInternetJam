using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class StoryManager : Node
{
    public static StoryManager Instance { get; private set; }
    private readonly Dictionary<string, TaskCompletionSource> _arrivals = new();

    public override void _Ready()
    {
        Instance = this;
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