using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Animator animator;
    [SerializeField] private bool spriteFacesLeft;
    private float horizontal;
    private float jumpBufferUntil = -1f;
    private float groundedUntil = -1f;
    private const float InputGrace = .12f;
    private bool jumpConsumed;
    private bool hasGroundedParameter;
    private float animationClock;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
    public bool IsGrounded { get; private set; }

    public bool ControlEnabled { get; private set; } = true;
    public bool IsMoving => ControlEnabled && Mathf.Abs(horizontal) > 0.05f;

    public void SetControlEnabled(bool value)
    {
        ControlEnabled = value;
        horizontal = 0f;
        jumpBufferUntil = groundedUntil = -1f;
        jumpConsumed = false;
        if (body != null) { body.linearVelocity = Vector2.zero; body.simulated = value; }
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetFloat("Speed", 0f);
    }

    public void Initialize(SpriteRenderer renderer, Sprite idle, Sprite walkA, Sprite walkB)
    {
        spriteRenderer = renderer;
        body = GetComponent<Rigidbody2D>();
        idleSprite = idle;
        walkFrames = new[] { walkA, walkB };
        animator = GetComponent<Animator>();
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body != null) { body.interpolation = RigidbodyInterpolation2D.Interpolate; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous; }
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var parameter in animator.parameters)
                if (parameter.name == "Grounded" && parameter.type == AnimatorControllerParameterType.Bool) hasGroundedParameter = true;
    }

    private void Update()
    {
        if (!ControlEnabled || Keyboard.current == null)
        {
            horizontal = 0f;
            return;
        }

        horizontal = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            horizontal -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            horizontal += 1f;

        if (spriteRenderer != null && Mathf.Abs(horizontal) > 0.05f)
            spriteRenderer.flipX = spriteFacesLeft ? horizontal > 0f : horizontal < 0f;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat("Speed", Mathf.Abs(horizontal));
            if (hasGroundedParameter) animator.SetBool("Grounded", IsGrounded);
        }
        else if (spriteRenderer != null && idleSprite != null)
        {
            if (Mathf.Abs(horizontal) > 0.05f && walkFrames != null && walkFrames.Length > 1 && walkFrames[0] != null && walkFrames[1] != null)
            {
                animationClock += Time.deltaTime * 6f;
                spriteRenderer.sprite = walkFrames[Mathf.FloorToInt(animationClock) % walkFrames.Length];
            }
            else
            {
                animationClock = 0f;
                spriteRenderer.sprite = idleSprite;
            }
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
            jumpBufferUntil = Time.time + InputGrace;
    }

    private void FixedUpdate()
    {
        if (body == null || !ControlEnabled)
            return;

        IsGrounded = false;
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
            if (contacts[i].normal.y > 0.6f) IsGrounded = true;
        if (IsGrounded && (!jumpConsumed || body.linearVelocity.y <= .25f))
        {
            groundedUntil = Time.time + InputGrace;
            jumpConsumed = false;
        }
        body.linearVelocity = new Vector2(horizontal * 3.8f, body.linearVelocity.y);
        if (!jumpConsumed && Time.time <= jumpBufferUntil && Time.time <= groundedUntil)
        {
            // Fixed launch speed: enough headroom for the one-unit terrain transitions.
            body.linearVelocity = new Vector2(body.linearVelocity.x, 9.4f);
            jumpBufferUntil = groundedUntil = -1f;
            jumpConsumed = true;
            IsGrounded = false;
        }
    }
}
