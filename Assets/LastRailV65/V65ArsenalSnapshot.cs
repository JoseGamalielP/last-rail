using System;
using LastRailV6.Combat;

[Serializable]
public sealed class V65ArsenalSnapshot
{
    public ExpeditionInventorySnapshot items;
    public int pistol, shotgun;
    public bool selected;
}
