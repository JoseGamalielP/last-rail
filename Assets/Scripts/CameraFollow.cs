using UnityEngine;

public sealed class CameraFollow : MonoBehaviour
{
    public Transform Target;
    public float MinX = -2.5f;
    public float MaxX = 2.5f;
    public float CenterY;
    public float LevelLeft = -13f;
    public float LevelRight = 13f;
    public SpriteRenderer FarBackground;
    public bool trackElevation;
    public float lookAhead;
    private Camera view;
    private float designSize;
    private float initialTargetY;
    private bool initialized;

    private void Awake() { view = GetComponent<Camera>(); if (view != null) designSize = view.orthographicSize; }

    private void LateUpdate()
    {
        if (Target == null || view == null) return;
        if (!initialized) { initialTargetY = Target.position.y; initialized = true; }

        Vector3 position = transform.position;
        // Keep the entire viewport inside the authored level at ultra-wide aspect ratios.
        if (view.aspect > 0f && LevelRight > LevelLeft)
            view.orthographicSize = Mathf.Max(.1f, Mathf.Min(designSize, (LevelRight - LevelLeft) * 0.5f / view.aspect));
        float halfWidth = view.orthographicSize * view.aspect;
        float left = Mathf.Max(MinX, LevelLeft + halfWidth);
        float right = Mathf.Min(MaxX, LevelRight - halfWidth);
        if (left > right) left = right = (LevelLeft + LevelRight) * 0.5f;
        float smoothing = 1f - Mathf.Exp(-Time.deltaTime * 5f);
        float desiredX=Target.position.x;
        if(lookAhead>0 && Target.TryGetComponent<PlayerController>(out var actor) && actor.IsMoving)desiredX+=actor.FacingDirection.x*lookAhead;
        position.x = Mathf.Clamp(Mathf.Lerp(position.x, Mathf.Clamp(desiredX, left, right), smoothing), left, right);
        // Preserve authored framing on flat ground; gently follow sustained elevation changes.
        float deltaY = Target.position.y - initialTargetY;
        float desiredY = CenterY + Mathf.Clamp(Mathf.Sign(deltaY) * Mathf.Max(0f, Mathf.Abs(deltaY) - .65f), trackElevation?-5f:-1.25f,trackElevation?5f:2.25f);
        position.y = Mathf.Lerp(position.y, desiredY, 1f - Mathf.Exp(-Time.deltaTime * 2.6f));
        position.z = -10f;
        transform.position = position;
        if (FarBackground != null && FarBackground.sprite != null)
        {
            Vector2 size = FarBackground.sprite.bounds.size;
            float scale = Mathf.Max(halfWidth * 2f / Mathf.Max(.01f,size.x), view.orthographicSize * 2f / Mathf.Max(.01f,size.y));
            FarBackground.transform.localScale = Vector3.one * scale;
        }
    }
}
