using UnityEngine;
using UnityEngine.InputSystem;

// Standalone mechanisms that do not replace or consume campaign mission pickups.
[DefaultExecutionOrder(100)]
public sealed class V3Mechanism : MonoBehaviour
{
    public enum MechanismKind { Switch, Gate, SupplyCrate, Destructible, Lift, Spores, Beacon, Rotor, Door, Generator, Document, Passage }
    [SerializeField] private MechanismKind kind;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Collider2D solid;
    [SerializeField] private V3Mechanism linked;
    [SerializeField] private Sprite alternate;
    [SerializeField] private Sprite transition;
    [SerializeField] private float range = 1.5f;
    [SerializeField] private float travel = 1.15f;
    [SerializeField] private float period = 4f;
    [SerializeField, TextArea(2, 5)] private string interactionText;
    private PlayerController player;
    private LastRailPrototype market;
    private CampaignStation station;
    private Rigidbody2D liftBody;
    private Vector3 origin;
    private Color initialColor;
    private bool activated;
    private int hits;
    private float lastDamage = -10f, lastAttack = -10f, time, physicsTime;
    private bool hazardActive;
    private Sprite initialSprite;
    private float transitionRemaining;
    private Bounds doorBounds;
    [SerializeField] private V3Mechanism powerSource;
    [SerializeField] private string contextualLabel;
    private V3Mechanism[] peers;
    private bool ConsumePress(bool attack)
    {
        return MarketInteractionInput.TryConsume(attack);
    }
    private bool Actionable => kind == MechanismKind.Door || kind == MechanismKind.Document || kind == MechanismKind.Passage || (!activated && ((kind == MechanismKind.Switch && linked != null) || kind == MechanismKind.Generator || kind == MechanismKind.SupplyCrate || kind == MechanismKind.Destructible));
    public bool CanUse => isActiveAndEnabled && Actionable && kind != MechanismKind.Destructible && Near;
    public string Prompt => !string.IsNullOrEmpty(contextualLabel) ? "E · " + contextualLabel : kind switch
    {
        MechanismKind.Door => activated ? "E · Cerrar puerta" : "E · Abrir puerta",
        MechanismKind.Document => "E · Leer documento",
        MechanismKind.Generator => "E · Activar generador",
        MechanismKind.SupplyCrate => "E · Recoger auxilio (+10 salud)",
        _ => "E · Activar mecanismo"
    };

    public static V3Mechanism NearestUse(V3Mechanism[] items, Vector3 position, ref float distance)
    {
        V3Mechanism nearest = null;
        foreach (var item in items)
        {
            if (item == null || !item.CanUse) continue;
            float next = Vector2.Distance(position, item.transform.position);
            if (next >= distance) continue;
            nearest = item; distance = next;
        }
        return nearest;
    }

    public string Use()
    {
        if (!CanUse || !ConsumePress(false)) return null;
        switch (kind)
        {
            case MechanismKind.Passage:
                return TryGetComponent<V6InteriorDoorway>(out var doorway) ? doorway.Traverse(player) : "Acceso fuera de servicio.";
            case MechanismKind.Door:
                if (!activated && powerSource != null && !powerSource.activated) return "Sin corriente. Busca el panel de alimentación.";
                if (activated && solid != null && player.TryGetComponent<Collider2D>(out var actor) && doorBounds.Intersects(actor.bounds))
                    return "Apártate del umbral para cerrar la puerta.";
                activated = !activated;
                if (solid != null) solid.enabled = !activated;
                SetState();
                return activated ? "Puerta abierta." : "Puerta cerrada.";
            case MechanismKind.Document:
                return string.IsNullOrWhiteSpace(interactionText) ? "La nota es ilegible." : interactionText;
            case MechanismKind.SupplyCrate:
                activated = true;
                if (market != null) market.V3Recover(10f); else if (station != null) station.V3Recover(10f);
                SetState();
                return "Alijo registrado · hasta 10 de salud recuperada.";
            case MechanismKind.Switch:
            case MechanismKind.Generator:
                activated = true;
                if (linked != null) linked.OpenGate();
                SetState();
                return string.IsNullOrWhiteSpace(interactionText) ? "Mecanismo activado." : interactionText;
            default: return null;
        }
    }
    private void Awake()
    {
        origin = transform.position;
        if (visual == null) visual = GetComponent<SpriteRenderer>();
        if (solid == null) solid = GetComponent<Collider2D>();
        if (kind == MechanismKind.Door && solid != null) doorBounds = solid.bounds;
        initialColor = visual != null ? visual.color : Color.white;
        initialSprite = visual != null ? visual.sprite : null;
        if (kind == MechanismKind.Lift)
        {
            liftBody = GetComponent<Rigidbody2D>();
            if (liftBody == null) liftBody = gameObject.AddComponent<Rigidbody2D>();
            liftBody.bodyType = RigidbodyType2D.Kinematic;
            liftBody.gravityScale = 0;
            liftBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }
    private void Start()
    {
        player = LastRailScene.Find<PlayerController>(gameObject.scene);
        market = LastRailScene.Find<LastRailPrototype>(gameObject.scene);
        station = LastRailScene.Find<CampaignStation>(gameObject.scene);
        peers = LastRailScene.All<V3Mechanism>(gameObject.scene);
    }
    private bool Near => player != null && player.ControlEnabled && Vector2.Distance(player.transform.position + Vector3.up*.5f,transform.position) <= range;
    private void Update()
    {
        time += Time.deltaTime;
        if (kind == MechanismKind.Rotor && visual != null)
        {
            visual.transform.Rotate(0f,0f,360f*Time.deltaTime/Mathf.Max(.3f,period));
            return;
        }
        if (transitionRemaining > 0f)
        {
            transitionRemaining -= Time.deltaTime;
            if (transitionRemaining <= 0f && visual != null && alternate != null) visual.sprite = alternate;
        }
        if (kind == MechanismKind.Beacon && visual != null)
        {
            var c = initialColor; c.a *= .55f + .45f*Mathf.Sin(time*Mathf.PI*2f/Mathf.Max(.5f,period))*.5f + .225f; visual.color = c;
        }
        if (kind == MechanismKind.Spores)
        {
            // First half of cycle harmless, last half visibly active; allow player to time passage.
            hazardActive = Mathf.Repeat(time, Mathf.Max(1f,period)) >= Mathf.Max(1f,period)*.5f;
            if (visual != null)
            {
                var c = initialColor;
                float phase = Mathf.Repeat(time, Mathf.Max(1f,period)) / Mathf.Max(1f,period);
                if (phase < .38f) visual.sprite = initialSprite;
                else if (phase < .5f && transition != null) visual.sprite = transition;
                else if (alternate != null) visual.sprite = alternate;
                c.a *= phase < .38f ? .82f : 1f; visual.color = c;
            }
        }
        if (kind == MechanismKind.Destructible && !activated && Near && IsNearestAction() &&
            Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && Time.time-lastAttack >= .3f)
        {
            if (!ConsumePress(true)) return;
            lastAttack = Time.time; hits++;
            if (hits >= 2) { activated = true; if (solid != null) solid.enabled = false; SetState(); }
            else if (visual != null) { if (transition != null) visual.sprite = transition; else visual.color = new Color(.78f,.72f,.68f,1f); }
        }
    }
    private bool IsNearestAction()
    {
        if (!Actionable || peers == null || player == null) return true;
        var point = player.transform.position + Vector3.up*.5f;
        float distance = (point-transform.position).sqrMagnitude;
        foreach (var peer in peers)
        {
            if (peer == null || peer == this || !peer.isActiveAndEnabled || !peer.Actionable || !peer.Near) continue;
            if ((kind == MechanismKind.Destructible) != (peer.kind == MechanismKind.Destructible)) continue;
            float next = (point-peer.transform.position).sqrMagnitude;
            if (next < distance || (Mathf.Approximately(next,distance) && peer.GetInstanceID() < GetInstanceID())) return false;
        }
        return true;
    }
    private void OpenGate()
    {
        if ((kind != MechanismKind.Gate && kind != MechanismKind.Door) || activated) return;
        activated = true; if (solid != null) solid.enabled = false; SetState();
    }
    private void SetState()
    {
        if (visual == null) return;
        if (kind == MechanismKind.Door && !activated)
        {
            transitionRemaining = 0f;
            visual.sprite = initialSprite;
            visual.color = initialColor;
            return;
        }
        if (alternate != null)
        {
            visual.color = Color.white;
            if (transition != null && kind != MechanismKind.Destructible) { visual.sprite = transition; transitionRemaining = .25f; }
            else visual.sprite = alternate;
        }
        else if (kind == MechanismKind.Door) visual.color = activated ? new Color(1,1,1,.25f) : initialColor;
        else if (kind == MechanismKind.Gate) visual.color = new Color(1,1,1,.2f);
        else visual.color = new Color(.63f,.79f,.68f,.65f);
    }
    private void FixedUpdate()
    {
        if (kind != MechanismKind.Lift || liftBody == null) return;
        physicsTime += Time.fixedDeltaTime;
        float y = origin.y + travel * (.5f-.5f*Mathf.Cos(physicsTime*Mathf.PI*2f/Mathf.Max(1f,period)));
        liftBody.MovePosition(new Vector2(origin.x,y));
    }
    private void OnTriggerStay2D(Collider2D other)
    {
        if (kind != MechanismKind.Spores || !hazardActive || Time.time-lastDamage < 1.1f) return;
        var actor = other.GetComponentInParent<PlayerController>();
        if (actor == null || actor != player || !actor.ControlEnabled) return;
        lastDamage = Time.time;
        if (market != null) market.TakeDamage(5f); else if (station != null) station.TakeDamage(5f);
    }
    private void OnGUI()
    {
        if (kind != MechanismKind.Destructible && kind != MechanismKind.Spores) return;
        if (!Near || activated || !IsNearestAction()) return;
        var old = LastRailUI.Begin();
        string label = kind == MechanismKind.Destructible ? "F · Romper barricada ("+hits+"/2)" : hazardActive ? "¡Peligro activo!" : "Peligro en pausa";
        if (label.Length > 0)
        {
            LastRailUI.Panel(new Rect(460,605,360,37));
            LastRailUI.Text(new Rect(472,610,336,27),label,true);
        }
        LastRailUI.End(old);
    }
}
