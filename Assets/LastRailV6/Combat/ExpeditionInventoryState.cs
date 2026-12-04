using System;
using System.Collections.Generic;

namespace LastRailV6.Combat
{
    [Serializable]
    public struct ExpeditionStack
    {
        public string id;
        public int quantity;

        public ExpeditionStack(string id, int quantity)
        {
            this.id = id;
            this.quantity = quantity;
        }
    }

    [Serializable]
    public sealed class ExpeditionInventorySnapshot
    {
        public ExpeditionStack[] items;
    }

    // Runtime state; only the detached stack array is serialized.
    public sealed class ExpeditionInventoryState
    {
        private Dictionary<string, int> quantities = new Dictionary<string, int>(StringComparer.Ordinal);

        public int Capacity { get; }
        public int TotalUnits { get; private set; }

        public ExpeditionInventoryState(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public int Count(string id) => id != null && quantities.TryGetValue(id, out int count) ? count : 0;

        public bool TryAdd(string id, int quantity)
        {
            if (!IsValidId(id) || quantity <= 0 || quantity > Capacity - TotalUnits)
                return false;

            quantities[id] = Count(id) + quantity;
            TotalUnits += quantity;
            return true;
        }

        public bool TryRemove(string id, int quantity)
        {
            int available = Count(id);
            if (quantity <= 0 || quantity > available)
                return false;

            if (available == quantity) quantities.Remove(id);
            else quantities[id] = available - quantity;
            TotalUnits -= quantity;
            return true;
        }

        public ExpeditionInventorySnapshot Capture()
        {
            var items = new ExpeditionStack[quantities.Count];
            int i = 0;
            foreach (var entry in quantities)
                items[i++] = new ExpeditionStack(entry.Key, entry.Value);
            Array.Sort(items, (a, b) => StringComparer.Ordinal.Compare(a.id, b.id));
            return new ExpeditionInventorySnapshot { items = items };
        }

        public bool TryRestore(ExpeditionInventorySnapshot snapshot)
        {
            if (snapshot?.items == null) return false;

            var replacement = new ExpeditionInventoryState(Capacity);
            foreach (var item in snapshot.items)
                if (replacement.Count(item.id) != 0 || !replacement.TryAdd(item.id, item.quantity))
                    return false;

            quantities = replacement.quantities;
            TotalUnits = replacement.TotalUnits;
            return true;
        }

        private static bool IsValidId(string id) => !string.IsNullOrWhiteSpace(id) &&
            !char.IsWhiteSpace(id[0]) && !char.IsWhiteSpace(id[id.Length - 1]);
    }
}
