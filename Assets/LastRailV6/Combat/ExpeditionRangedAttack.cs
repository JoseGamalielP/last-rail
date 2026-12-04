using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastRailV6.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController), typeof(ExpeditionInventory), typeof(AudioSource))]
    [DefaultExecutionOrder(100)] // Read facing and control after the existing player and missions update.
    [AddComponentMenu("Last Rail/Expedition Ranged Attack")]
    public sealed class ExpeditionRangedAttack : MonoBehaviour
    {
        [Header("Ataque 2D")]
        [SerializeField] private Transform shotOrigin;
        [SerializeField] private LayerMask hitLayers = Physics2D.DefaultRaycastLayers;
        [SerializeField, Min(.1f)] private float range = 7f;
        [SerializeField, Min(1f)] private float damage = 18f;
        [SerializeField, Min(.05f)] private float shotInterval = .35f;

        [Header("Munición")]
        [SerializeField] private string ammoId = "ammo";
        [SerializeField, Min(1)] private int magazineCapacity = 6;
        [SerializeField, Min(0)] private int initialLoaded = 6;
        [SerializeField, Min(.05f)] private float reloadSeconds = 1.1f;

        [Header("Feedback")]
        [SerializeField] private bool showHud = true;
        [SerializeField] private Vector2 hudPosition = new Vector2(20f, 122f);
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Range(0f, 1f)] private float audioVolume = .65f;
        [SerializeField] private AudioClip shotClip;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private AudioClip reloadClip;
        [SerializeField] private Sprite pistolArt, shotgunArt;
        [SerializeField] private Sprite muzzleArt;
        private SpriteRenderer muzzle;
        private SpriteRenderer heldWeapon;
        private bool shotgun;
        private int shotgunLoaded = 2;
        private float flashUntil;
        private Vector2 flashFrom, flashTo;
        private LineRenderer flash;
        public int SelectedLoaded => shotgun ? shotgunLoaded : loaded;
        public bool UsingShotgun => shotgun;
        public bool ShowEquipped => isActiveAndEnabled && pistolArt;
        private string AmmoType => shotgun ? "shell" : ammoId;
        private int ActiveCapacity => shotgun ? 2 : MagazineCapacity;
        private int ActiveLoaded { get=>SelectedLoaded;set {if(shotgun)shotgunLoaded=value;else loaded=value;} }

        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
        private PlayerController player;
        private ExpeditionInventory inventory;
        private Collider2D playerCollider;
        private int loaded;
        private float nextShotAt;
        private float reloadStartedAt;
        private float reloadEndsAt = -1f;
        private float feedbackUntil;
        private string feedback;

        private int MagazineCapacity => Mathf.Max(1, magazineCapacity);
        private bool IsReloading => reloadEndsAt >= 0f;
        public bool ReloadActive => isActiveAndEnabled && IsReloading && CanAct;
        public float ReloadFraction => Mathf.InverseLerp(reloadStartedAt,reloadEndsAt,Time.time);
        private bool CanAct => player != null && player.isActiveAndEnabled && player.ControlEnabled;

#if UNITY_EDITOR
        private void Reset()
        {
            const string audioFolder = "Assets/LastRailV6/ProductionKit/Audio/";
            audioSource = GetComponent<AudioSource>();
            shotClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(audioFolder + "switch.wav");
            impactClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(audioFolder + "hit.wav");
            reloadClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(audioFolder + "crate.wav");
        }
#endif

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            inventory = GetComponent<ExpeditionInventory>();
            playerCollider = GetComponent<Collider2D>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            loaded = Mathf.Clamp(initialLoaded, 0, MagazineCapacity);
            if(pistolArt)
            {
                var part=new GameObject("Arma en mano");part.transform.SetParent(transform,false);
                heldWeapon=part.AddComponent<SpriteRenderer>();
                var actor=GetComponent<SpriteRenderer>();
                if(actor){heldWeapon.sortingLayerID=actor.sortingLayerID;heldWeapon.sortingOrder=actor.sortingOrder+2;heldWeapon.sharedMaterial=actor.sharedMaterial;}
                flash=part.AddComponent<LineRenderer>();flash.positionCount=2;flash.widthMultiplier=.038f;
                flash.useWorldSpace=true;flash.sortingLayerID=SortingLayer.NameToID("Effects");flash.startColor=new Color(1,.92f,.55f);flash.endColor=new Color(.94f,.60f,.25f,.28f);
                flash.sharedMaterial=heldWeapon.sharedMaterial;flash.enabled=false;
                if(muzzleArt)
                {
                    var fx=new GameObject("V7 · destello");fx.transform.SetParent(transform,false);
                    muzzle=fx.AddComponent<SpriteRenderer>();muzzle.sprite=muzzleArt;
                    muzzle.sortingLayerID=SortingLayer.NameToID("Effects");muzzle.sortingOrder=10;muzzle.color=new Color(1,.83f,.49f);muzzle.enabled=false;
                }
            }
        }

        private void Start()
        {
            if(!LastRailCampaign.IsExpeditionScene(gameObject.scene.name))return;
            var pack=LastRailCampaign.Arsenal;
            if(pack==null)return;
            if(inventory.State.TryRestore(pack.items))
            {
                loaded=Mathf.Clamp(pack.pistol,0,MagazineCapacity);shotgunLoaded=Mathf.Clamp(pack.shotgun,0,2);
                shotgun=pack.selected&&shotgunArt&&LastRailCampaign.Station>=3;
            }
        }

        public V65ArsenalSnapshot Capture() => new V65ArsenalSnapshot { items=inventory.State.Capture(),pistol=loaded,shotgun=shotgunLoaded,selected=shotgun };

        private void OnDisable()
        {
            reloadEndsAt = -1f;
            feedbackUntil = 0f;
        }

        private void Update()
        {
            if (!CanAct)
            {
                reloadEndsAt = -1f;
                return;
            }
            if (Time.timeScale <= 0f) return;

            float now = Time.time;
            if (IsReloading && now >= reloadEndsAt) FinishReload(now);

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.enabled) return;
            if (keyboard.gKey.wasPressedThisFrame && shotgunArt && LastRailCampaign.Station>=3 && !IsReloading) shotgun=!shotgun;
            if (keyboard.kKey.wasPressedThisFrame) StartReload(now);
            else if (keyboard.jKey.wasPressedThisFrame) Fire(now);
        }

        private void StartReload(float now)
        {
            if (IsReloading || ActiveLoaded >= ActiveCapacity) return;
            if (inventory.State.Count(AmmoType) == 0)
            {
                ShowFeedback("Sin reserva", now);
                return;
            }

            reloadStartedAt = now;
            GetComponent<V7ActorArt>()?.Pose("reload",shotgun?1.5f:1.05f);
            reloadEndsAt = now + (shotgun?1.55f:Mathf.Max(.05f, reloadSeconds));
        }

        private void FinishReload(float now)
        {
            reloadEndsAt = -1f;
            var state = inventory.State;
            int rounds = Mathf.Min(ActiveCapacity - ActiveLoaded, state.Count(AmmoType));
            if (!state.TryRemove(AmmoType, rounds))
            {
                ShowFeedback("Sin reserva", now);
                return;
            }

            ActiveLoaded += rounds;
            Play(reloadClip);
            ShowFeedback("Recarga completa", now);
        }

        private void Fire(float now)
        {
            if (IsReloading || now < nextShotAt) return;
            if (ActiveLoaded <= 0)
            {
                ShowFeedback("Cargador vacío", now);
                return;
            }

            ActiveLoaded--;
            GetComponent<V7ActorArt>()?.Pose("shoot",shotgun?.21f:.14f);
            nextShotAt = now + (shotgun?.78f:Mathf.Max(.05f, shotInterval));
            Play(shotClip);

            var origin=Origin();
            var direction=player.FacingDirection;
            var enemy = FindTarget(origin,direction,shotgun?4.6f:range,out bool blocked,out float travel);
            flashFrom=origin;flashTo=origin+direction*travel;flashUntil=now+.09f;
            if(heldWeapon)player.Recoil(-direction.x*(shotgun?.72f:.25f));
            bool didHit=enemy;
            if (enemy)
            {
                enemy.ReceiveDamage(shotgun?14f:Mathf.Max(1f,damage));
            }
            // Each virtual pellet resolves its own first contact, including solid cover.
            if(shotgun)foreach(float dy in new[]{-.21f,-.105f,.105f,.21f})
            {
                var pellet=FindTarget(origin,new Vector2(direction.x,dy).normalized,4.6f,out bool stopped,out _);
                blocked|=stopped;
                if(pellet){pellet.ReceiveDamage(11f);didHit=true;}
            }
            if(didHit)Play(impactClip);
            ShowFeedback(didHit ? "Impacto" : blocked ? "Disparo bloqueado" : "Sin impacto",now);
        }

        private Vector2 Origin()
        {
            var center=playerCollider&&playerCollider.enabled?(Vector2)playerCollider.bounds.center:(Vector2)transform.position;
            // Cast from the shoulder, not through a wall from an extended muzzle.
            return heldWeapon?center+Vector2.up*.14f:shotOrigin?(Vector2)shotOrigin.position:center;
        }

        private EnemyController FindTarget(Vector2 origin,Vector2 aim,float distanceMax,out bool blocked,out float travel)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(hitLayers);

            var scene = gameObject.scene;
            int count = scene.GetPhysicsScene2D().Raycast(origin,aim,Mathf.Max(.1f,distanceMax), filter, hits);
            EnemyController target = null;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider == null || collider == playerCollider || collider.gameObject.scene != scene || collider.transform.IsChildOf(transform))
                    continue;

                var enemy = collider.GetComponentInParent<EnemyController>();
                if (enemy != null && enemy.IsDefeated) continue;
                if (enemy != null && !enemy.isActiveAndEnabled) enemy = null;

                float distance = hits[i].distance;
                // If solid cover and an enemy coincide, cover wins the tie.
                if (distance > nearest || (distance == nearest && (target == null || enemy != null))) continue;
                nearest = distance;
                target = enemy;
            }
            blocked = target == null && nearest < float.PositiveInfinity;
            travel=Mathf.Min(nearest,distanceMax);
            return target;
        }

        private void LateUpdate()
        {
            if(!heldWeapon)return;
            var art=shotgun?shotgunArt:pistolArt;
            if(heldWeapon.sprite!=art)heldWeapon.sprite=art;
            heldWeapon.enabled=CanAct && !player.HasDrawnController;
            float sign=player.FacingDirection.x;
            var hand=Origin()+Vector2.right*sign*(shotgun?.31f:.23f);
            if(Time.time<flashUntil)hand-=Vector2.right*sign*.06f;
            heldWeapon.transform.position=hand;
            heldWeapon.flipX=sign<0;
            heldWeapon.transform.localScale=Vector3.one*((shotgun?.65f:.36f)/(Mathf.Max(.001f,art.bounds.size.x)*Mathf.Max(.001f,Mathf.Abs(transform.lossyScale.x))));
            heldWeapon.transform.rotation=Quaternion.Euler(0,0,IsReloading?-21f*sign:0f);
            flash.enabled=CanAct&&Time.time<flashUntil&&!player.HasDrawnController; // Marco702 dibuja el fogonazo en la boca del cañón.
            if(flash.enabled){flash.SetPosition(0,flashFrom+Vector2.right*sign*.16f);flash.SetPosition(1,flashTo);}
            if(muzzle)
            {
                muzzle.enabled=flash.enabled && !player.DrawnShot;
                if(muzzle.enabled)
                {
                    muzzle.flipX=sign<0;muzzle.transform.position=hand+Vector2.right*sign*(shotgun?.48f:.29f);
                    muzzle.transform.localScale=Vector3.one*((shotgun?.69f:.48f)/(Mathf.Max(.01f,muzzleArt.bounds.size.x)*Mathf.Max(.01f,Mathf.Abs(transform.lossyScale.x))));
                }
            }
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && audioSource != null && audioSource.isActiveAndEnabled)
                audioSource.PlayOneShot(clip, audioVolume);
        }

        private void ShowFeedback(string message, float now)
        {
            feedback = message;
            feedbackUntil = now + .8f;
        }

        private void OnGUI()
        {
            if (!showHud || !CanAct || Time.timeScale <= 0f || Event.current.type != EventType.Repaint) return;

            var old = LastRailUI.Begin();
            try
            {
                float x = hudPosition.x, y = hudPosition.y;
                float now = Time.time;
                LastRailUI.Panel(new Rect(x, y, 232f, 62f));
                LastRailUI.Text(new Rect(x + 10f, y + 5f, 212f, 20f),
                    $"{(shotgun?"Escopeta":"Pistola")} {ActiveLoaded}/{ActiveCapacity} · {inventory.State.Count(AmmoType)} reserva", true);
                LastRailUI.Text(new Rect(x + 10f, y + 25f, 212f, 24f), IsReloading ? "Recargando…" :
                    now < feedbackUntil ? feedback : LastRailCampaign.Station>=3 ? "J · Disparo  K · Recarga  G · Arma" : "J · Disparo   K · Recarga", true);
                if (IsReloading)
                    LastRailUI.Bar(new Rect(x + 10f, y + 52f, 212f, 4f),
                        Mathf.InverseLerp(reloadStartedAt, reloadEndsAt, now), new Color(.52f, .92f, .95f));
            }
            finally { LastRailUI.End(old); }
        }
    }
}
