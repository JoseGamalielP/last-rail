using UnityEngine;

// Tilemap art is authored in the scene. This helper sets the precise physics of slopes
// and pass-through platforms at scene startup without regenerating the level.
[DisallowMultipleComponent]
public sealed class V3Surface : MonoBehaviour
{
    [SerializeField] private int mode; // 0 one-way; 1 slope rising right; 2 rising left.
    private void Awake()
    {
        if (mode == 0)
        {
            var collider = GetComponent<Collider2D>();
            if (collider == null) return;
            var effector = GetComponent<PlatformEffector2D>();
            if (effector == null) effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useOneWayGrouping = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            effector.surfaceArc = 160f;
            collider.usedByEffector = true;
            return;
        }
        var polygon = GetComponent<PolygonCollider2D>();
        if (polygon == null) polygon = gameObject.AddComponent<PolygonCollider2D>();
        polygon.pathCount = 1;
        polygon.SetPath(0, mode == 1
            ? new[] { new Vector2(-.5f,-.5f),new Vector2(.5f,-.5f),new Vector2(.5f,.5f) }
            : new[] { new Vector2(-.5f,-.5f),new Vector2(.5f,-.5f),new Vector2(-.5f,.5f) });
    }
}
