using UnityEngine;

// References for the on-foot regression; optional scenery is not treated as a mission marker.
public sealed class V65Route : MonoBehaviour
{
    public int Station;
    public Transform[] VisitTargets;
    public Transform Contact, Exit;
}
