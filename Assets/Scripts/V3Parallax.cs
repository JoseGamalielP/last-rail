using UnityEngine;

// One independent strip. Camera motion is expressed as perceived speed relative to gameplay.
// Source sprite remains editable in the scene; only two mirror copies are created at runtime.
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class V3Parallax : MonoBehaviour
{
    [SerializeField, Range(0f, 1.5f)] private float factor = .2f;
    [SerializeField] private SpriteRenderer layerRenderer;
    [SerializeField] private bool coverViewport;
    [SerializeField] private float anchorY;
    [SerializeField] private bool mirrorRepeat = true;
    private Camera view;
    private SpriteRenderer[] copies;
    private Vector3 originalScale;
    private float origin, cameraOrigin, width;
    private bool originalFlip;
    private float lastWidth = -1f, lastHeight = -1f;
    private float baseCameraY;
    private void Start()
    {
        if (layerRenderer == null) layerRenderer = GetComponent<SpriteRenderer>();
        view = LastRailScene.Find<Camera>(gameObject.scene);
        if (view == null || layerRenderer == null || layerRenderer.sprite == null) { enabled = false; return; }
        originalScale = transform.localScale; origin = transform.position.x; cameraOrigin = view.transform.position.x;
        originalFlip = layerRenderer.flipX; baseCameraY = view.transform.position.y;
        copies = new SpriteRenderer[coverViewport ? 0 : 2];
        for (int i = 0; i < copies.Length; i++)
        {
            var g = new GameObject("Parallax repeat " + (i+1));
            g.transform.SetParent(transform.parent, false);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = layerRenderer.sprite; r.sharedMaterial = layerRenderer.sharedMaterial;
            r.sortingLayerID = layerRenderer.sortingLayerID; r.sortingOrder = layerRenderer.sortingOrder;
            r.color = layerRenderer.color; r.flipY = layerRenderer.flipY;
            r.maskInteraction = layerRenderer.maskInteraction;
            copies[i] = r;
        }
        UpdateStrip();
    }
    private void LateUpdate() { if (view != null && layerRenderer != null) UpdateStrip(); }
    private void UpdateStrip()
    {
        var bounds = layerRenderer.sprite.bounds.size;
        var scale = originalScale;
        float viewportWidth = Mathf.Max(.1f, 2f * view.orthographicSize * view.aspect);
        // At least a viewport per strip; never distort aspect ratio.
        float viewportHeight = 2f * view.orthographicSize;
        if (!Mathf.Approximately(viewportWidth,lastWidth) || !Mathf.Approximately(viewportHeight,lastHeight))
        {
            float scaleFactor = Mathf.Max(1f, (viewportWidth + .05f) / Mathf.Max(.01f, bounds.x * Mathf.Abs(scale.x)));
            if (coverViewport) scaleFactor = Mathf.Max(scaleFactor, (viewportHeight+1f)/Mathf.Max(.01f,bounds.y*Mathf.Abs(scale.y)));
            transform.localScale = new Vector3(scale.x * scaleFactor, scale.y * scaleFactor, scale.z);
            width = bounds.x * Mathf.Abs(transform.lossyScale.x);
            lastWidth = viewportWidth; lastHeight = viewportHeight;
            foreach (var copy in copies) if (copy != null) copy.transform.localScale = transform.localScale;
        }
        if (width < .01f) return;
        float cameraX = view.transform.position.x;
        if (coverViewport)
        {
            // A sky is a single image, not a repeating strip of suns or moons.
            float margin = Mathf.Max(0f,(width-viewportWidth)*.5f-.02f);
            float drift = Mathf.Clamp(origin-cameraOrigin-(cameraX-cameraOrigin)*factor,-margin,margin);
            var pivotOffset = transform.TransformVector(layerRenderer.sprite.bounds.center);
            transform.position = new Vector3(cameraX+drift-pivotOffset.x,view.transform.position.y-pivotOffset.y,transform.position.z);
            return;
        }
        float nominal = origin + (cameraX - cameraOrigin) * (1f-factor);
        int index = Mathf.RoundToInt((cameraX-nominal)/width);
        float x = nominal + index*width;
        float y = coverViewport ? view.transform.position.y : anchorY + bounds.y * Mathf.Abs(transform.lossyScale.y)/2f + (view.transform.position.y-baseCameraY)*(1f-factor)*.35f;
        transform.position = new Vector3(x,y,transform.position.z);
        layerRenderer.flipX = originalFlip ^ (mirrorRepeat && (index & 1) != 0);
        for (int i = 0; i < copies.Length; i++)
        {
            int side = i == 0 ? -1 : 1;
            copies[i].transform.position = new Vector3(x+side*width,y,transform.position.z);
            copies[i].flipX = originalFlip ^ (mirrorRepeat && ((index+side)&1)!=0);
        }
    }
    private void OnEnable() { if (copies != null) foreach (var r in copies) if (r != null) r.enabled = true; }
    private void OnDisable() { if (copies != null) foreach (var r in copies) if (r != null) r.enabled = false; }
    private void OnDestroy()
    {
        if (copies == null) return;
        foreach (var r in copies) if (r != null) Destroy(r.gameObject);
    }
}
