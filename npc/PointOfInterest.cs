using Godot;
using System;

[GlobalClass]
public partial class PointOfInterest : Marker3D
{
	[Export] public float Interest = 1.0f;
	[Export(PropertyHint.Range, "1,5,1")] public int Capacity = 3;
	[Export] public float MinStay = 8.0f;
	[Export] public float MaxStay = 20.0f;

	private readonly Npc[] _visitors = new Npc[5];
	private static readonly Vector3[] _spots =
	[
		Vector3.Zero,
		new Vector3(-2, 0, 1),
		new Vector3(2, 0, 1),
		new Vector3(-1, 0, 3),
		new Vector3(1, 0, 3)
	];

	public int Count { get; private set; }

	public bool TryReserve(Npc npc, out Vector3 spot)
	{
		spot = npc.GlobalPosition;
		if (Count >= Capacity) return false;

		int index = Array.IndexOf(_visitors, null);
		if (index == -1) return false;

		Leave(npc);
		_visitors[index] = npc;
		Count++;
		spot = ToGlobal(_spots[index]);
		return true;
	}

	public void Leave(Npc npc)
	{
		int index = Array.IndexOf(_visitors, npc);
		if (index == -1) return;

		_visitors[index] = null;
		Count--;
	}

	public Npc GetCompany(Npc npc)
	{
		foreach (Npc visitor in _visitors)
		{
			if (visitor == null || visitor == npc || visitor.Moving) continue;
			if (visitor.GlobalPosition.DistanceTo(npc.GlobalPosition) < 6)
				return visitor;
		}
		return null;
	}
}
