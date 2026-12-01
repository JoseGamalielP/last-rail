using TMPro;
using UnityEngine;

// Hide only labels whose complete bounds do not fit the viewport; no text is clipped at level edges.
[DefaultExecutionOrder(150)]
[RequireComponent(typeof(Camera))]
public sealed class WorldLabelVisibility : MonoBehaviour
{
    private Camera view;
    private Renderer[] labels;
    private void Start()
    {
        view = GetComponent<Camera>();
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var label in LastRailScene.All<TextMeshPro>(gameObject.scene, true))
            if (label.TryGetComponent<Renderer>(out var renderer)) list.Add(renderer);
        labels = list.ToArray();
    }
    private void LateUpdate()
    {
        if (labels == null || view == null) return;
        foreach (var label in labels)
        {
            if (label == null) continue;
            var min = view.WorldToViewportPoint(label.bounds.min);
            var max = view.WorldToViewportPoint(label.bounds.max);
            label.enabled = min.z > 0 && min.x >= .015f && min.y >= .02f && max.x <= .985f && max.y <= .98f;
        }
    }
}
