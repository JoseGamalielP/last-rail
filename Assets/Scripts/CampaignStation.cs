using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Shared gameplay for stations 2–5. Geometry and actor references are serialized in the actual scene.
public sealed class CampaignStation : MonoBehaviour
{
    [SerializeField] private int station = 2;
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform contact;
    [SerializeField] private Transform exit;
    [SerializeField] private string contactName;
    [SerializeField] private string opening;
    [SerializeField] private string request;
    [SerializeField] private string completed;
    [SerializeField] private string resourceName = "suministros";
    [SerializeField] private int required = 3;
    private EnemyController[] enemies;
    private Camera stationCamera;
    private SupplyPickup[] pickups;
    private V3Mechanism[] mechanisms;
    private float health, fuel, cooldown, lastX;
    private int parts, collected, provisions, medical, stage, reputation, allegiance, ending;
    private bool departing;
    private string dialogue, prompt;
    private string shownDialogue;
    private float shownUntil;
    private bool IsDefeated => health <= 0f;
    private string StationName => LastRailCampaign.Titles[Mathf.Clamp(station - 1,0,4)];

    private void Start()
    {
        if(contact)Actor703.Attach(contact,contact.GetComponentInChildren<SpriteRenderer>(),station==2?"farmer":station==5?"technologist":"rodrigo",null,player?player.transform:null);
        LastRailCampaign.EnsureStation(station);
        health = LastRailCampaign.Health; fuel = LastRailCampaign.Fuel; parts = LastRailCampaign.Parts;
        allegiance = LastRailCampaign.Allegiance;
        player ??= LastRailScene.Find<PlayerController>(gameObject.scene);
        stationCamera = LastRailScene.Find<Camera>(gameObject.scene);
        pickups = LastRailScene.All<SupplyPickup>(gameObject.scene);
        mechanisms = LastRailScene.All<V3Mechanism>(gameObject.scene);
        enemies = LastRailScene.All<EnemyController>(gameObject.scene);
        if (player == null || contact == null || exit == null || pickups.Length < required)
        {
            Debug.LogError("LAST RAIL: referencias de estación incompletas: " + StationName, this);
            enabled = false; return;
        }
        foreach (var enemy in enemies) enemy.Initialize(player.transform, TakeDamage);
        lastX = player.transform.position.x;
        dialogue = opening;
    }
    private void Update()
    {
        if (departing) return;
        if (ending != 0) { if (LastRailUI.Pressed(Key.Escape)) LastRailCampaign.ToMenu(); return; }
        if (IsDefeated) { if (LastRailUI.Pressed(Key.R)) Retry(); return; }
        if (LastRailUI.Pressed(Key.Escape)) { LastRailCampaign.ToMenu(); return; }
        if (player == null) return;
        if (player.transform.position.y < -12f) { TakeDamage(health); return; }
        float actual = Mathf.Abs(player.transform.position.x - lastX); lastX = player.transform.position.x;
        if (player.IsMoving) fuel = Mathf.Max(0, fuel - Mathf.Min(actual, 3.8f * Time.deltaTime) * .022f);
        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
        if (LastRailUI.Pressed(Key.F) && cooldown <= 0f)
        {
            cooldown = .35f;
            EnemyController nearest = null; float range = 1.65f;
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy.IsDefeated) continue;
                float distance = Vector2.Distance(player.transform.position, enemy.transform.position);
                if (distance < range) { range = distance; nearest = enemy; }
            }
            if (nearest != null && MarketInteractionInput.TryConsume(true)) player.BeginStrike(.23f,()=>{
                if(!nearest || nearest.IsDefeated || Vector2.Distance(player.transform.position,nearest.transform.position)>=1.65f)return;
                nearest.ReceiveDamage(25f); dialogue = nearest.IsDefeated ? "Enemigo derrotado." : "Golpe certero.";
            });
        }
        bool interact = LastRailUI.Pressed(Key.E);
        bool nearContact = Vector2.Distance(player.transform.position, contact.position) < 1.9f;
        bool nearExit = Vector2.Distance(player.transform.position, exit.position) < 2.1f;
        if (station == 4 && stage == 2 && nearContact)
        {
            prompt = "1: apoyar colonias · 2: seguir solo · 3: pactar con Cuervo";
            if (LastRailUI.Pressed(Key.Digit1)) ResolveCentral(1);
            if (LastRailUI.Pressed(Key.Digit2)) ResolveCentral(2);
            if (LastRailUI.Pressed(Key.Digit3)) ResolveCentral(3);
            return;
        }
        if (station == 5 && stage == 3 && nearExit)
        {
            prompt = "1: conectar colonias · 2: activar e irse · 3: ceder control a Cuervo";
            if (LastRailUI.Pressed(Key.Digit1)) Finish(1);
            if (LastRailUI.Pressed(Key.Digit2)) Finish(2);
            if (LastRailUI.Pressed(Key.Digit3)) Finish(3);
            return;
        }
        if (stage == 3 && nearExit)
        {
            prompt = "E  Subir al Tren Fénix";
            if (interact) { player.GetComponent<V7ActorArt>()?.Pose("interact",.35f); departing = true; LastRailCampaign.Depart(station + 1, health, fuel, parts, provisions, medical, reputation, allegiance); }
            return;
        }
        SupplyPickup nearestSupply = null; float pickupRange = 1.45f;
        if (stage == 1)
            foreach (var pickup in pickups)
            {
                if (pickup == null || pickup.Collected || !pickup.gameObject.activeInHierarchy) continue;
                float distance = Vector2.Distance(player.transform.position, pickup.transform.position);
                if (distance < pickupRange) { pickupRange = distance; nearestSupply = pickup; }
            }
        if (nearestSupply != null)
        {
            prompt = "E  Recuperar " + nearestSupply.name;
            if (interact) { player.GetComponent<V7ActorArt>()?.Pose("interact",.3f); Collect(nearestSupply); }
        }
        else if (nearContact && (stage == 0 || stage == 2))
        {
            prompt = stage == 0 ? "E  Hablar con " + contactName : stage == 2 ? "E  Entregar " + resourceName : stage == 1 ? "Recupera los recursos y vuelve" : "Dirígete a la salida (derecha)";
            if (interact && stage == 0) { Actor703.Talk(contact);stage = 1; dialogue = request; }
            else if (interact && stage == 2 && station != 4) { player.GetComponent<V7ActorArt>()?.Pose("interact",.35f); CompleteMission(); }
        }
        else
        {
            float distance = float.PositiveInfinity;
            var mechanism = V3Mechanism.NearestUse(mechanisms, player.transform.position, ref distance);
            prompt = mechanism != null ? mechanism.Prompt : nearExit && stage < 3 ? "Completa primero la misión de esta estación." : "";
            if (interact && mechanism != null) { player.GetComponent<V7ActorArt>()?.Pose("interact",.3f); dialogue = mechanism.Use() ?? dialogue; }
        }
    }
    private void Collect(SupplyPickup supply)
    {
        if (supply.Collected) return;
        supply.Collected = true; supply.gameObject.SetActive(false); collected++;
        switch (supply.Kind)
        {
            case SupplyKind.Food: provisions++; health = Mathf.Min(100,health+8); break;
            case SupplyKind.Medkit: medical++; health = Mathf.Min(100,health+20); break;
            case SupplyKind.Fuel: fuel = Mathf.Min(100,fuel+18); break;
            case SupplyKind.Parts: parts++; break;
        }
        dialogue = "Recurso recuperado: " + collected + "/" + required;
        if (collected >= required) { stage = 2; dialogue = "Recursos completos. Regresa con " + contactName + "."; }
    }
    private void CompleteMission()
    {
        Actor703.Talk(contact);
        if (stage != 2) return;
        stage = 3; fuel = Mathf.Min(100,fuel+20); reputation++; dialogue = completed;
    }
    private void ResolveCentral(int choice)
    {
        if (stage != 2) return;
        allegiance = choice; stage = 3;
        if (choice == 1) { fuel = Mathf.Max(0,fuel-8); reputation += 2; dialogue = "Rodrigo: las colonias contarán con nosotros. Continúa a Génesis."; }
        else if (choice == 2) { fuel = Mathf.Min(100,fuel+15); dialogue = "Marco decide continuar por su cuenta."; }
        else { fuel = Mathf.Min(100,fuel+30); reputation--; dialogue = "El Cuervo ofrece combustible a cambio del control de Génesis."; }
    }
    private void Finish(int choice)
    {
        if (stage != 3 || ending != 0) return;
        ending = LastRailCampaign.Finish(choice,reputation);
        player.SetControlEnabled(false);
    }
    public void V3Recover(float amount) { if (!IsDefeated && !departing && ending == 0) health = Mathf.Min(100f, health + Mathf.Max(0f, amount)); }
    public void TakeDamage(float amount)
    {
        if (IsDefeated || departing || ending != 0 || amount <= 0f) return;
        health = Mathf.Max(0,health-amount);
        if(player)player.GetComponent<V7ActorArt>()?.Pose("hurt",.28f);
        dialogue = IsDefeated ? "Marco ha caído." : "Marco recibió daño.";
        if (IsDefeated) { player?.SetControlEnabled(false); player?.GetComponent<V7ActorArt>()?.Pose("down",999f); }
    }
    private void Retry() => SceneManager.LoadScene(gameObject.scene.name);
    private void OnGUI()
    {
        if (IsDefeated) { LastRailUI.Defeat(Retry); return; }
        var old = LastRailUI.Begin();
        if (ending != 0)
        {
            LastRailUI.Panel(new Rect(220,190,840,340));
            LastRailUI.Title(new Rect(250,220,780,68), ending == 1 ? "HÉROE" : ending == 2 ? "SOLITARIO" : "TRAIDOR");
            LastRailUI.Text(new Rect(250,300,780,105), ending == 1 ? "La planta de Génesis devuelve la energía. Las colonias se reconectan gracias al Tren Fénix." : ending == 2 ? "Marco activa la instalación y continúa su viaje por cuenta propia." : "El Cuervo obtiene el control de la instalación. El futuro de las colonias queda en manos de su facción.");
            if (LastRailUI.Button(new Rect(250,440,780,50), "Menú principal")) LastRailCampaign.ToMenu();
            LastRailUI.End(old); return;
        }
        if(shownDialogue!=dialogue){shownDialogue=dialogue;shownUntil=Time.time+6f;}
        LastRailUI.Expedition(StationName,health,fuel,collected,required,stage == 0 ? "Habla con " + contactName : stage == 1 ? "Recupera " + resourceName : stage == 2 ? "Regresa con " + contactName : station == 5 ? "Activa el núcleo de Génesis" : "Sube al Tren Fénix, extremo derecho",prompt,Time.time<shownUntil?dialogue:"");
        if (stage < 3) DrawTag(contact, contactName, 1.6f);
        if (stage == 3) DrawTag(exit, station == 5 ? "CONSOLA GÉNESIS" : "EMBARQUE FÉNIX", 1.45f);
        if (stage == 1 && pickups != null)
            foreach (var item in pickups)
                if (item != null && !item.Collected) DrawTag(item.transform, item.name, .55f);
        LastRailUI.End(old);
    }
    private void DrawTag(Transform target, string label, float height)
    {
        if (target == null || stationCamera == null) return;
        var screen = stationCamera.WorldToScreenPoint(target.position + Vector3.up * height);
        float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        float x = (screen.x - (Screen.width - 1280 * scale) / 2f) / scale;
        float y = (Screen.height - screen.y - (Screen.height - 720 * scale) / 2f) / scale;
        float width = Mathf.Clamp(label.Length * 8f + 20f, 112f, 300f);
        if (screen.z <= 0 || x < 0 || x > 1280 || y < 240 || y > 695) return;
        x = Mathf.Clamp(x, 12 + width/2, 1268 - width/2);
        LastRailUI.Panel(new Rect(x-width/2,y-14,width,26));
        LastRailUI.Text(new Rect(x-width/2+7,y-13,width-14,25),label,true);
    }
}
