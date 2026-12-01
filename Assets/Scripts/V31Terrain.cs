using UnityEngine;
using UnityEngine.Tilemaps;

// Merge neighboring solid tile colliders to prevent tiny internal seams catching actors.
[DisallowMultipleComponent]
[RequireComponent(typeof(TilemapCollider2D))]
[DefaultExecutionOrder(-100)]
public sealed class V31Terrain : MonoBehaviour
{
    private void Awake()
    {
        var tiles = GetComponent<TilemapCollider2D>();
        if (tiles == null || !tiles.enabled) return;
        var body = GetComponent<Rigidbody2D>();
        if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var composite = GetComponent<CompositeCollider2D>();
        if (composite == null) composite = gameObject.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        composite.sharedMaterial = tiles.sharedMaterial;
        tiles.extrusionFactor = .01f;
        tiles.compositeOperation = Collider2D.CompositeOperation.Merge;
        tiles.ProcessTilemapChanges();
        if (composite.generationType == CompositeCollider2D.GenerationType.Manual) composite.GenerateGeometry();
        // If import or deferred generation leaves the composite empty, preserve the original solid terrain.
        if (composite.pathCount == 0)
        {
            tiles.compositeOperation = Collider2D.CompositeOperation.None;
            composite.enabled = false;
            Debug.LogWarning("V3.1: terreno compuesto sin rutas; se conserva TilemapCollider2D original.", this);
        }
    }
}
