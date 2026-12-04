using System;
using UnityEngine;

public sealed class EnemyController : MonoBehaviour
{
    private enum Archetype { Inherited, Common, Runner, Heavy }
    [SerializeField] private Archetype archetype;
    public enum Behavior { Idle, Patrol, Chase, Telegraph, Recover, Hurt, Dead }
    public Behavior Current { get; private set; }
    private float home, patrolDirection = 1f, detectRange=8f, impulse;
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
    private void Awake()
    {
        home=transform.position.x;
        if(archetype==Archetype.Runner&&!rangedAttack){maxHealth*=.75f;moveSpeed*=1.45f;attackInterval*=.83f;detectRange=9f;}
        if(archetype==Archetype.Heavy&&!rangedAttack){maxHealth*=1.23f;moveSpeed*=.77f;attackInterval*=1.22f;}
        health=Mathf.Max(1f,maxHealth);solidFilter=new ContactFilter2D{useTriggers=false};
    }
    private float attackTimer;
    private Collider2D ownCollider;
    private Rigidbody2D body;
    private Animator animator;
    private float hurtTimer;
    private float strikeTimer;
    private float windupRemaining;
    private string animationState;
    private readonly RaycastHit2D[] queryHits = new RaycastHit2D[32];
    private ContactFilter2D solidFilter;

    public bool IsDefeated => health <= 0f;
    public bool LastStrikeConnected {get;private set;}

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
        var id=name.ToLowerInvariant();string skin=id.Contains("francotirador")?"crow_sniper":id.Contains("bandido")?"crow_bandit":id.Contains("cuervo")?"the_crow_boss":id.Contains("colosal")?"colossal_mutant":id.Contains("espor")?"spore_enemy":archetype==Archetype.Runner?"infectado_rapido":archetype==Archetype.Heavy?"infectado_pesado":"infectado";
        Actor703.Attach(transform,spriteRenderer,skin,this,target,spriteFacesLeft);
    }

    private void FixedUpdate()
    {
        if (IsDefeated || target == null || body == null)
            return;

        if (targetController != null && !targetController.ControlEnabled)
        {
            windupRemaining = 0f;
            body.linearVelocity = new Vector2(0, body.linearVelocity.y);
            PlayState("Idle");
            return;
        }
        float distance = Vector2.Distance(transform.position, target.position);
        hurtTimer -= Time.fixedDeltaTime;
        strikeTimer -= Time.fixedDeltaTime;
        bool canMove=hurtTimer<=0f&&strikeTimer<=0f&&windupRemaining<=0f;
        bool chase=distance<detectRange&&(!rangedAttack?Mathf.Abs(target.position.y-transform.position.y)<2.6f:true)&&CanAttack();
        bool patrol=archetype!=Archetype.Inherited&&!chase&&canMove;
        bool isWalking=canMove&&(patrol||(chase&&Mathf.Abs(target.position.x-transform.position.x)>(rangedAttack?attackRange*.8f:.75f)));
        if(patrol&&Mathf.Abs(transform.position.x-home)>2.45f)patrolDirection=Mathf.Sign(home-transform.position.x);
        float direction=patrol?patrolDirection:Mathf.Sign(target.position.x-transform.position.x);
        if(spriteRenderer&&direction!=0f)spriteRenderer.flipX=spriteFacesLeft?direction>0:direction<0;
        float velocityX = 0f;
        if (isWalking)
        {
            float step = Time.fixedDeltaTime * moveSpeed;
            if (!HasObstacleAhead(direction, step + 0.08f)&&(archetype==Archetype.Inherited||HasFloor(direction)))
            {
                velocityX = direction * moveSpeed * (patrol ? .54f : 1f);
            }
            else { isWalking=false;if(patrol)patrolDirection=-patrolDirection; }
        }
        // Dynamic body keeps gravity and contacts authoritative; never teleport the enemy.
        body.linearVelocity = new Vector2(velocityX+impulse,body.linearVelocity.y);
        impulse=Mathf.MoveTowards(impulse,0f,11f*Time.fixedDeltaTime);

        attackTimer -= Time.fixedDeltaTime;
        if (windupRemaining > 0f)
        {
            windupRemaining = Mathf.Max(0f, windupRemaining - Time.fixedDeltaTime);
            if (windupRemaining == 0f && hurtTimer <= 0f && distance <= attackRange && CanAttack())
            { LastStrikeConnected=true;damageCallback?.Invoke(hitDamage);if(archetype!=Archetype.Inherited&&targetController&&targetController.ControlEnabled)targetController.Recoil(Mathf.Sign(target.position.x-transform.position.x)*1.45f); }
        }
        else if (distance <= attackRange && attackTimer <= 0f && hurtTimer <= 0f && CanAttack())
        {
            attackTimer = attackInterval;
            LastStrikeConnected=false;
            windupRemaining = archetype==Archetype.Heavy ? .44f : rangedAttack ? .30f : .24f;
            strikeTimer = windupRemaining+.26f;
        }
        PlayState(hurtTimer > 0 ? "Hurt" : strikeTimer > 0 ? "Attack" : isWalking ? "Walk" : "Idle");
        Current=hurtTimer>0?Behavior.Hurt:windupRemaining>0?Behavior.Telegraph:strikeTimer>0?Behavior.Recover:isWalking?(patrol?Behavior.Patrol:Behavior.Chase):Behavior.Idle;
    }

    private bool HasFloor(float direction)
    {
        if(!ownCollider)return false;
        var b=ownCollider.bounds;
        int count=Physics2D.Raycast(new Vector2(b.center.x+direction*(b.extents.x+.15f),b.min.y+.62f),Vector2.down,solidFilter,queryHits,1.35f);
        for(int i=0;i<count;i++)if(!IgnoreCollider(queryHits[i].collider)&&queryHits[i].normal.y>.4f)return true;
        return false;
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
        windupRemaining = 0f;
        hurtTimer = 0.35f;
        if(archetype!=Archetype.Inherited&&target)impulse=Mathf.Sign(transform.position.x-target.position.x)*1.5f;
        PlayState("Hurt");
        if (IsDefeated)
        {
            Current=Behavior.Dead;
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
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            int hash = Animator.StringToHash(state);
            if (animator.HasState(0, hash)) { animator.Play(hash); return; }
        }
        if (spriteRenderer != null)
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
