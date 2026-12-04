using UnityEngine;

// Presentation follows the authoritative actor, without changing movement, bounds or attack timing.
[DisallowMultipleComponent]
[DefaultExecutionOrder(220)]
public sealed class V7ActorArt : MonoBehaviour
{
    public Sprite idle, gait, brace, impact, down;
    public bool authoredFacesLeft = true;
    public Color tone = Color.white;
    public float height = 1.3f;
    public AudioClip step;
    private const string ArtChildName = "V7 · representación del actor";
    private const string AudioChildName = "V7 · pasos";
    private SpriteRenderer source, art;
    private PlayerController player;
    private EnemyController enemy;
    private Rigidbody2D body;
    private Collider2D physicsShape;
    private AudioSource stepAudio;
    private float phase, visualTime, poseUntil;
    private string pose;
    private bool initialized;

    private void Awake()
    {
        source=GetComponent<SpriteRenderer>();
        if(!source){enabled=false;return;}
        player=GetComponent<PlayerController>();enemy=GetComponent<EnemyController>();body=GetComponent<Rigidbody2D>();physicsShape=GetComponent<Collider2D>();

        var child=transform.Find(ArtChildName);
        if(child)art=child.GetComponent<SpriteRenderer>();
        if(!art)
        {
            child=new GameObject(ArtChildName).transform;
            child.SetParent(transform,false);
            art=child.gameObject.AddComponent<SpriteRenderer>();
        }
        art.sharedMaterial=source.sharedMaterial;
        art.sortingLayerID=source.sortingLayerID;art.sortingOrder=source.sortingOrder;
        if(step)stepAudio=GetOrCreateStepAudio();
        // Keep the original Animator and renderer as the source of the authored frames.
        initialized=true;
        ApplyArtVisibility(false);
    }

    private void OnEnable()
    {
        if(!initialized)return;
        ApplyArtVisibility(art&&art.sprite);
    }

    private void OnDisable()
    {
        if(stepAudio)stepAudio.Stop();
        RestoreSource();
        if(art)art.enabled=false;
    }

    private void OnDestroy()=>RestoreSource();

    private AudioSource GetOrCreateStepAudio()
    {
        var child=transform.Find(AudioChildName);
        if(child&&child.TryGetComponent(out AudioSource existing))return existing;
        child=new GameObject(AudioChildName).transform;
        child.SetParent(transform,false);
        var created=child.gameObject.AddComponent<AudioSource>();
        created.playOnAwake=false;created.spatialBlend=0f;created.volume=.22f;
        return created;
    }

    private void RestoreSource()
    {
        if(source)source.forceRenderingOff=false;
    }

    private void ApplyArtVisibility(bool visible)
    {
        if(art)art.enabled=visible;
        if(source)source.forceRenderingOff=visible;
    }

    public void Pose(string value,float duration=.23f){pose=value;poseUntil=Time.time+duration;if(player)player.Present(value,duration);}
    private bool wasGrounded;

    private void LateUpdate()
    {
        if(!initialized||!art||!source)return;
        var sprite=source.sprite;
        float vx=body?body.linearVelocity.x:0, vy=body?body.linearVelocity.y:0;
        float speed=Mathf.Abs(vx);
        bool ground=player ? player.IsGrounded : Mathf.Abs(vy)<.2f;
        if(player&&ground&&!wasGrounded&&vy<.2f&&! (Time.time<poseUntil))Pose("land",.13f);
        wasGrounded=ground;
        visualTime+=Time.deltaTime;
        float sign=player ? player.FacingDirection.x : (source.flipX ? 1 : -1);
        bool posed=Time.time<poseUntil;
        float lean=0f, squash=1f;
        Color tint=tone;
        if(enemy)
        {
            var state=enemy.Current;
            if(idle) sprite=state switch
            {
                EnemyController.Behavior.Dead=>down?down:sprite,
                EnemyController.Behavior.Hurt=>impact?impact:sprite,
                EnemyController.Behavior.Telegraph=>brace?brace:sprite,
                EnemyController.Behavior.Chase or EnemyController.Behavior.Patrol=>gait&&Mathf.FloorToInt(visualTime*8)%2==0?gait:idle,
                _=>idle
            };
            lean=state==EnemyController.Behavior.Telegraph?sign*7f:state==EnemyController.Behavior.Hurt?sign*10f:0f;
            tint=state switch {
                EnemyController.Behavior.Telegraph=>Color.Lerp(tone,new Color(1f,.54f,.28f),.36f+Mathf.Sin(Time.time*19)*.18f),
                EnemyController.Behavior.Hurt=>new Color(1,.74f,.60f), _=>tone };
        }
        else
        {
            if(player && player.HasDrawnController) { /* La silueta y la pose están dibujadas. */ }
            else if(posed)
            {
                switch(pose)
                {
                    case "hurt": tint=new Color(1,.64f,.54f);lean=9f*sign;break;
                    case "down": tint=Color.Lerp(tone,new Color(.55f,.55f,.55f),.45f);lean=78f*sign;squash=.82f;break;
                    case "reload": lean=5f*sign;break;
                    case "interact": lean=-5f*sign;break;
                    case "shoot": lean=-4f*sign;break;
                    case "melee": lean=12f*sign;break;
                    case "land": squash=.93f;break;
                    default: lean=5f*sign;break;
                }
            }
            else lean=ground ? -.9f*vx : Mathf.Clamp(-vy*.8f,-7f,7f)*sign;
            if(ground&&speed>1.3f)
            {
                phase+=speed*Time.deltaTime;
                if(phase>=1.23f){phase-=1.23f;if(stepAudio)stepAudio.PlayOneShot(step,.56f+Mathf.Sin(visualTime*5)*.13f);}
            }
        }
        if(!sprite){ApplyArtVisibility(false);return;}
        art.sprite=sprite;art.flipX=enemy&&idle ? (sign>0)==authoredFacesLeft : source.flipX;
        float parentScale=Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.y));
        float worldScale=enemy&&idle ? height/Mathf.Max(.15f,sprite.bounds.size.y) : 1f;
        // Existing artwork on Marco remains at its authored scale. The enemy skin uses an independent fixed silhouette height.
        art.transform.localScale=new Vector3(worldScale/parentScale,worldScale/parentScale*squash,1f);
        art.transform.localRotation=Quaternion.Euler(0,0,lean);
        float floor=enemy&&physicsShape&&physicsShape.enabled?physicsShape.bounds.min.y:transform.position.y;
        float feet=enemy&&idle?floor-sprite.bounds.min.y*worldScale:transform.position.y;
        if(posed&&pose=="down"&&!(player && player.HasDrawnController))feet-=.12f;
        art.transform.position=new Vector3(transform.position.x,feet,transform.position.z);
        art.color=tint;
        ApplyArtVisibility(true);
    }
}
