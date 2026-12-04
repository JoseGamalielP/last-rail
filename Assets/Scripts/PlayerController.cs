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
    private float motorX, impulseX;
    private LastRailV6.Combat.ExpeditionRangedAttack arsenal;
    private bool drawnController, airborne, movingJump;
    private float landedUntil;
    private string lastLoadout="";
    private float readyAt=-10, gaitPhase;
    private string action; private float actionStart,actionDuration;
    private Collider2D feetShape;
    private readonly RaycastHit2D[] supports=new RaycastHit2D[8];
    private bool launchedForArt;
    private System.Action pendingStrike;
    public void BeginStrike(float duration,System.Action impact)
    {
        if(!ControlEnabled)return;
        GetComponent<V7ActorArt>()?.Pose("melee",duration);
        if(drawnController)pendingStrike=impact;else impact();
    }
    public bool DrawnShot => drawnController && (action=="ShotgunShoot"||action=="PistolShoot") && Time.time<actionStart+actionDuration;
    public bool HasDrawnController => drawnController;
    public void Present(string pose,float duration)
    {
        if(!drawnController || (action=="Death" && !ControlEnabled))return;
        string next=pose switch {"down"=>"Death","hurt"=>"Hurt","interact"=>"Interact","shoot"=>arsenal && arsenal.UsingShotgun?"ShotgunShoot":"PistolShoot","melee"=>"Melee",_=>null};
        if(next==null || (next=="Hurt" && action==next && Time.time-actionStart<.12f))return;
        pendingStrike=null;
        action=next=="PistolShoot"||next=="ShotgunShoot" ? next+(IsGrounded&&Mathf.Abs(body.linearVelocity.x)>.35f?"Moving":"") : next;actionStart=Time.time;actionDuration=next=="Death"?1.25f:duration;
    }
    public bool DrawnAction { get; private set; }
    public bool DrawnReload => drawnController && ControlEnabled && arsenal && arsenal.ReloadActive;
    [SerializeField] private float acceleration = 31f, airAcceleration = 19f, braking = 39f;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
    public bool IsGrounded { get; private set; }

    public bool ControlEnabled { get; private set; } = true;
    public bool IsMoving => ControlEnabled && Mathf.Abs(horizontal) > 0.05f;
    public Vector2 FacingDirection { get; private set; } = Vector2.right;

    public void SetControlEnabled(bool value)
    {
        ControlEnabled = value;
        pendingStrike=null;
        if(value)action=null;
        horizontal = 0f;
        motorX = impulseX = 0f;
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
        feetShape=GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteFacesLeft != spriteRenderer.flipX)
            FacingDirection = Vector2.left;
        animator = GetComponent<Animator>();
        if(GetComponent<V7ActorArt>() && LastRailCampaign.IsExpeditionScene(gameObject.scene.name))
        {
            var controller=Resources.Load<RuntimeAnimatorController>("Marco702");
            if(controller){if(!animator)animator=gameObject.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;drawnController=true;arsenal=GetComponent<LastRailV6.Combat.ExpeditionRangedAttack>();}
        }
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

        if (Mathf.Abs(horizontal) > 0.05f)
        {
            FacingDirection = horizontal < 0f ? Vector2.left : Vector2.right;
            if (spriteRenderer != null)
                spriteRenderer.flipX = spriteFacesLeft ? horizontal > 0f : horizontal < 0f;
        }

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            if(!drawnController){animator.SetFloat("Speed", Mathf.Abs(horizontal));
            if (hasGroundedParameter) animator.SetBool("Grounded", IsGrounded);}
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
        float target = horizontal * 3.8f;
        motorX = Mathf.MoveTowards(motorX,target, (Mathf.Abs(target)<.01f?braking:IsGrounded?acceleration:airAcceleration)*Time.fixedDeltaTime);
        body.linearVelocity = new Vector2(motorX + impulseX, body.linearVelocity.y);
        impulseX = Mathf.MoveTowards(impulseX,0f,15f*Time.fixedDeltaTime);
        if (!jumpConsumed && Time.time <= jumpBufferUntil && Time.time <= groundedUntil)
        {
            // Fixed launch speed: enough headroom for the one-unit terrain transitions.
            body.linearVelocity = new Vector2(body.linearVelocity.x, 9.4f);
            jumpBufferUntil = groundedUntil = -1f;
            jumpConsumed = true;
            movingJump=Mathf.Abs(body.linearVelocity.x)>.35f;
            launchedForArt=true;
            IsGrounded = false;
        }
    }

    public void Recoil(float x) => impulseX = Mathf.Clamp(impulseX+x,-3.4f,3.4f);

    // Sample after combat Update but before V7ActorArt copies the renderer.
    private void LateUpdate()
    {
        if(!drawnController)return;
        if(body.linearVelocity.y<=0)launchedForArt=false;
        bool onFloor=IsGrounded && !launchedForArt && !airborne;
        if(!onFloor && !launchedForArt && feetShape && feetShape.enabled){
            var filter=new ContactFilter2D{useTriggers=false};filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
            int n=feetShape.Cast(Vector2.down,filter,supports,.09f);
            for(int i=0;i<n;i++)if(supports[i].normal.y>.6f && (!airborne || (supports[i].distance<.015f && supports[i].point.y<=feetShape.bounds.min.y+.12f && Vector2.Dot(body.linearVelocity,supports[i].normal)>-.65f))){onFloor=true;break;}
        }
        bool walking=onFloor && (IsMoving || Mathf.Abs(motorX)>.12f) && Mathf.Abs(body.linearVelocity.x)>.12f;
        animator.SetFloat("Speed",walking?1:0);if(hasGroundedParameter)animator.SetBool("Grounded",onFloor);
        if(airborne && onFloor)landedUntil=Time.time+.22f;
        if(!airborne && !onFloor && !jumpConsumed)movingJump=Mathf.Abs(body.linearVelocity.x)>.35f;
        airborne=!onFloor;
        string state=null; float t=0;
        string loadout=arsenal && arsenal.ShowEquipped?(arsenal.UsingShotgun?"Shotgun":"Pistol"):"";
        if(lastLoadout!=loadout){lastLoadout=loadout;readyAt=Time.time;}
        if(action!=null && (action=="Death" || Time.time<actionStart+actionDuration)){state=action;t=Mathf.Clamp01((Time.time-actionStart)/actionDuration);}
        else if(DrawnReload){state=arsenal.UsingShotgun?"ShotgunReload":"PistolReload";t=arsenal.ReloadFraction;}
        else if(ControlEnabled && (airborne || Time.time<landedUntil))
        {
            state=movingJump?"RunningJump":"Jump";
            t=body.linearVelocity.y>7?.05f:body.linearVelocity.y>1.4f?.25f:.45f;
            if(!airborne){state="Land";t=1-(landedUntil-Time.time)/.22f;}
            else if(body.linearVelocity.y< -1.4f){state="Fall";t=Mathf.InverseLerp(-1.4f,-10f,body.linearVelocity.y)*.79f;}
            if(loadout!=""){state=(state=="RunningJump"?"Jump":state)+loadout;if(airborne && state.StartsWith("Jump"))t=Mathf.InverseLerp(9.4f,0,body.linearVelocity.y)*.99f;}
        }
        else if(ControlEnabled && loadout!="" && !walking && Time.time-readyAt<.24f){state=loadout+"Ready";t=(Time.time-readyAt)/.24f;}
        else if(ControlEnabled && loadout!="" && !walking && action!=null && action.StartsWith(loadout+"Shoot") && Time.time-actionStart-actionDuration<.12f){state=loadout+"Recovery";t=(Time.time-actionStart-actionDuration)/.12f;}
        // En un frame largo no saltar el contacto (tercer dibujo de cinco).
        bool strike=pendingStrike!=null && ControlEnabled && Time.timeScale>0 && action=="Melee" && Time.time-actionStart>=actionDuration*.4f;
        if(strike){state="Melee";t=.41f;}
        if(state!=null){animator.Play("Base Layer."+state,0,Mathf.Min(t,.999f));animator.Update(0);}
        else if(walking){gaitPhase=Mathf.Repeat(gaitPhase+Mathf.Abs(body.linearVelocity.x)*Time.deltaTime/(loadout==""?2.85f:3.04f),1f);animator.Play("Base Layer.Walk"+loadout,0,gaitPhase);animator.Update(0);}
        else {gaitPhase=0;string target="Base Layer.Idle"+loadout;if(!animator.GetCurrentAnimatorStateInfo(0).IsName(target)){animator.Play(target,0,0);animator.Update(0);}}
        if(strike){var hit=pendingStrike;pendingStrike=null;hit();}
        DrawnAction=state!=null;
    }
    private void OnDisable()=>pendingStrike=null;
}
