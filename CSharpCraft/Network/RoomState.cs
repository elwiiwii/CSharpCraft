namespace CSharpCraft.Network;

internal sealed class RoomState
{
    private readonly List<PlayerSlot> _slots = [];

    internal IReadOnlyList<PlayerSlot> Slots => _slots;

    internal int PlayerCount => _slots.Count;

    internal int AddPlayer()
    {
        int number = 1;
        while (Contains(number)) number++;

        PlayerSlot slot = new(number, IsHost: number == 1, IsReady: false);
        int insertAt = _slots.FindIndex(s => s.Number > number);
        if (insertAt < 0) _slots.Add(slot);
        else _slots.Insert(insertAt, slot);

        return number;
    }

    internal bool RemovePlayer(int number)
    {
        int index = _slots.FindIndex(s => s.Number == number);
        if (index < 0) return false;

        _slots.RemoveAt(index);
        return true;
    }

    internal bool SetReady(int number, bool ready)
    {
        int index = _slots.FindIndex(s => s.Number == number);
        if (index < 0) return false;

        _slots[index] = _slots[index] with { IsReady = ready };
        return true;
    }

    internal bool Contains(int number) => _slots.Exists(s => s.Number == number);

    internal void ApplySnapshot(IReadOnlyList<PlayerSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);

        _slots.Clear();
        _slots.AddRange(slots);
    }
}
