using UnityEngine;

public enum SupplyKind { Food, Medkit, Fuel, Parts }

public sealed class SupplyPickup : MonoBehaviour
{
    public SupplyKind Kind;
    public bool Collected;

    [SerializeField] private SpriteRenderer itemRenderer;
    [SerializeField] private SpriteRenderer markerRenderer;
    private float baseY;
    private float phase;

    public void Initialize(SpriteRenderer item, SpriteRenderer marker)
    {
        itemRenderer = item;
        markerRenderer = marker;
    }

    private void Awake()
    {
        baseY = transform.position.y;
        phase = Mathf.Abs(GetInstanceID() % 19) * 0.31f;
        itemRenderer ??= GetComponent<SpriteRenderer>();
        if (markerRenderer == null)
            markerRenderer = transform.Find("Marcador de recogida")?.GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (Collected)
            return;

        Vector3 position = transform.position;
        position.y = baseY + Mathf.Sin(Time.time * 2.6f + phase) * 0.055f;
        transform.position = position;

        if (markerRenderer != null)
        {
            Color color = markerRenderer.color;
            color.a = 0.62f + Mathf.Sin(Time.time * 3.2f + phase) * 0.14f;
            markerRenderer.color = color;
        }
    }
}
