using UnityEngine;

public sealed class NpcIdleAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    private float clock;

    public void Initialize(SpriteRenderer renderer, Sprite[] animationFrames)
    {
        spriteRenderer = renderer;
        frames = animationFrames;
    }

    private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        clock += Time.deltaTime * 2.5f;
        spriteRenderer.sprite = frames[Mathf.FloorToInt(clock) % frames.Length];
    }
}
