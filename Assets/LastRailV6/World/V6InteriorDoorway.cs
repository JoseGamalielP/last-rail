using UnityEngine;

/// <summary>Links two authored thresholds in the same station. The player, mission and inventory remain in the same scene.</summary>
public sealed class V6InteriorDoorway : MonoBehaviour
{
    [SerializeField] private Transform arrival;
    [SerializeField] private Transform framing;
    [SerializeField] private float orthographicSize = 5.2f;
    [SerializeField] private string location;
    [SerializeField] private AudioClip latch;
    public string Label => location;
    public Transform Arrival => arrival;

    public string Traverse(PlayerController player)
    {
        if (!arrival || !player || !player.TryGetComponent<Rigidbody2D>(out var body)) return "Acceso fuera de servicio.";
        var view = LastRailScene.Find<Camera>(gameObject.scene);
        if (!view || !view.TryGetComponent<CameraFollow>(out var follow)) return "Acceso fuera de servicio.";
        follow.enabled = !framing;
        var destination = arrival.position;
        body.position = destination;
        body.linearVelocity = Vector2.zero;
        player.transform.position = destination;
        if (framing)
        {
            view.orthographicSize = orthographicSize;
            view.transform.position = new Vector3(framing.position.x, framing.position.y, -10f);
        }
        else view.transform.position = new Vector3(destination.x, follow.CenterY, -10f);
        if (latch && view.TryGetComponent<AudioSource>(out var audio)) audio.PlayOneShot(latch,.36f);
        return location;
    }
}
