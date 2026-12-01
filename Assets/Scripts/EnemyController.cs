using System;
using UnityEngine;

public sealed class EnemyController : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite walkSprite;
    [SerializeField] private bool spriteFacesLeft;
    private Transform target;
    private Action<float> damageCallback;
    [SerializeField] private float maxHealth = 75f;
    [SerializeField] private float moveSpeed = 1.25f;
    [SerializeField] private float hitDamage = 8f;
    [SerializeField] private Sprite defeatedSprite;
    [SerializeField] private Sprite attackSprite;
    [SerializeField] private Sprite hurtSprite;
    [SerializeField] private bool rangedAttack;
    [SerializeField] private float attackRange = 1.05f;
    [SerializeField] private float attackInterval = 1.4f;
    private float health = 75f;
    private PlayerController targetController;
    private void Awake() { health = Mathf.Max(1f, maxHealth); solidFilter = new ContactFilter2D { useTriggers = false }; }
    private float attackTimer;
    private Collider2D ownCollider;
    private Rigidbody2D body;
    private Animator animator;
    private float hurtTimer;
    private float strikeTimer;
    private string animationState;
    private readonly RaycastHit2D[] queryHits = new RaycastHit2D[32];
    private ContactFilter2D solidFilter;

    public bool IsDefeated => health <= 0f;

    private void Start()
    {
        if (target != null) return;
        var player = LastRailScene.Find<PlayerController>(gameObject.scene);
        var game = LastRailScene.Find<LastRailPrototype>(gameObject.scene);
        if (player != null && game != null) Initialize(player.transform, game.TakeDamage);
        else if (player != null) { var station = LastRailScene.Find<CampaignStation>(gameObject.scene); if (station != null) Initialize(player.transform, station.TakeDamage); }
    }

    public void ConfigureVisual(SpriteRenderer renderer, Sprite idle, Sprite walk)
    {
        spriteRenderer = renderer;
        idleSprite = idle;
        walkSprite = walk;
    }

    public void Initialize(Transform targetTransform, Action<float> onDamage)
    {
        target = targetTransform;
        targetController = target != null ? target.GetComponent<PlayerController>() : null;
        damageCallback = onDamage;
        ownCollider = GetComponent<Collider2D>();
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void FixedUpdate()
    {
        if (IsDefeated || target == null || body == null)
            return;

        if (targetController != null && !targetController.ControlEnabled)
        {
            body.linearVelocity = new Vector2(0, body.linearVelocity.y);
            PlayState("Idle");
            return;
        }
        float distance = Vector2.Distance(transform.position, target.position);
        hurtTimer -= Time.fixedDeltaTime;
        strikeTimer -= Time.fixedDeltaTime;
        bool isWalking = Mathf.Abs(target.position.x - transform.position.x) > (rangedAttack ? attackRange * .8f : .75f) && distance < 8f && hurtTimer <= 0f && strikeTimer <= 0f;
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = spriteFacesLeft ? target.position.x > transform.position.x : target.position.x < transform.position.x;
        }
        float velocityX = 0f;
        if (isWalking)
        {
            float direction = Mathf.Sign(target.position.x - transform.position.x);
            float step = Time.fixedDeltaTime * moveSpeed;
            if (!HasObstacleAhead(direction, step + 0.08f))
            {
                velocityX = direction * moveSpeed;
            }
            else isWalking = false;
        }
        // Dynamic body keeps gravity and contacts authoritative; never teleport the enemy.
        body.linearVelocity = new Vector2(velocityX, body.linearVelocity.y);

        attackTimer -= Time.fixedDeltaTime;
        if (distance <= attackRange && attackTimer <= 0f && hurtTimer <= 0f && CanAttack())
        {
            attackTimer = attackInterval;
            strikeTimer = 0.45f;
            damageCallback?.Invoke(hitDamage);
        }
        PlayState(hurtTimer > 0 ? "Hurt" : strikeTimer > 0 ? "Attack" : isWalking ? "Walk" : "Idle");
    }

    private bool CanAttack()
    {
        var other = target.GetComponent<Collider2D>();
        if (ownCollider == null || other == null) return false;
        int count = Physics2D.Linecast(ownCollider.bounds.center, other.bounds.center, solidFilter, queryHits);
        for (int i = 0; i < count; i++)
        {
            var collider = queryHits[i].collider;
            if (IgnoreCollider(collider)) continue;
            return false;
        }
        return true;
    }

    private bool HasObstacleAhead(float direction, float distance)
    {
        if (ownCollider == null) return true;
        Bounds bounds = ownCollider.bounds;
        Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.25f);
        int count = Physics2D.BoxCast(origin, new Vector2(bounds.size.x * 0.8f, 0.22f), 0f, new Vector2(direction, 0f), solidFilter, queryHits, distance);
        for (int i = 0; i < count; i++)
        {
            var hit = queryHits[i];
            var collider = hit.collider;
            if (IgnoreCollider(collider) || (collider.usedByEffector && collider.GetComponent<PlatformEffector2D>() != null) || hit.normal.y > .55f) continue;
            return true;
        }

        return false;
    }

    private bool IgnoreCollider(Collider2D collider)
    {
        return collider == null || collider == ownCollider || collider.isTrigger || collider.gameObject.scene != gameObject.scene || collider.transform.IsChildOf(transform) || (target != null && (collider.transform == target || collider.transform.IsChildOf(target)));
    }

    public void ReceiveDamage(float amount)
    {
        if (IsDefeated || amount <= 0f)
            return;

        health = Mathf.Max(0f, health - amount);
        hurtTimer = 0.35f;
        PlayState("Hurt");
        if (IsDefeated)
        {
            PlayState("Defeated");
            if (animator == null && defeatedSprite != null && spriteRenderer != null) spriteRenderer.sprite = defeatedSprite;
            if (ownCollider != null) ownCollider.enabled = false;
            if (body != null) body.simulated = false;
        }
    }

    private void PlayState(string state)
    {
        if (animationState == state) return;
        animationState = state;
        if (animator != null && animator.runtimeAnimatorController != null) animator.Play(state);
        else if (spriteRenderer != null)
        {
            Sprite frame = state switch
            {
                "Walk" => walkSprite,
                "Attack" => attackSprite,
                "Hurt" => hurtSprite,
                "Defeated" => defeatedSprite,
                _ => idleSprite
            };
            if (frame != null) spriteRenderer.sprite = frame;
            else if (idleSprite != null) spriteRenderer.sprite = idleSprite;
        }
    }
}
