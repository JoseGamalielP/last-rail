using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class LastRailPrototype : MonoBehaviour
{
    private const float StreetY = -4.35f;
    private const float CharacterScale = 0.70f;

    [SerializeField] private List<SupplyPickup> supplies = new();
    [SerializeField] private PlayerController player;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text fuelText;
    [SerializeField] private TMP_Text suppliesText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image fuelFill;
    [SerializeField] private Image actionPanel;
    [SerializeField] private Image dialoguePanel;

    [SerializeField] private Transform npc;
    [SerializeField] private EnemyController infected;
    private int missionStage;
    private int collectedSupplies;
    private float health = 100f;
    private float fuel = 68f;
    private float dialogueTimer;
    [SerializeField] private bool presentationV7;
    private float attackCooldown;
    private EnemyController[] sceneEnemies;
    private MarketInteractive[] sceneInteractives;
    private V3Mechanism[] mechanisms;
    private int lastHudHealth = -1, lastHudFuel = -1, lastHudSupplies = -1, lastHudParts = -1, lastHudStage = -1;
    private bool lastHudDefeated;
    private float lastPlayerX;
    private bool leaving;
    public bool IsDefeated => health <= 0f;
    private const float TrainX = -10.4f;
    [SerializeField] private Transform trainExit;

    private static Sprite whiteSprite;
    private static Dictionary<Color, Sprite> coloredSprites = new();

    private void Start()
    {
        ResolveSceneReferences();
        if(npc)Actor703.Attach(npc,npc.GetComponentInChildren<SpriteRenderer>(),"elena",null,player?player.transform:null);
        if(presentationV7 && healthText && healthText.canvas)healthText.canvas.enabled=false;
        LastRailCampaign.EnsureStation(1);
        health = LastRailCampaign.Health;
        fuel = LastRailCampaign.Fuel;
        MechanicalParts = LastRailCampaign.Parts;
        sceneEnemies = LastRailScene.All<EnemyController>(gameObject.scene);
        sceneInteractives = LastRailScene.All<MarketInteractive>(gameObject.scene);
        mechanisms = LastRailScene.All<V3Mechanism>(gameObject.scene);
        if (player != null) lastPlayerX = player.transform.position.x;
        if (player == null || npc == null || promptText == null || dialogueText == null || objectiveText == null)
            Debug.LogError("LAST RAIL: faltan referencias esenciales del Mercado.", this);
        // Scene geometry and visuals are authored in the editor, never rebuilt in Awake.
        if (Application.isPlaying && player != null)
            foreach (var enemy in sceneEnemies) enemy.Initialize(player.transform, TakeDamage);
        SetDialogue("Radio: La Estación del Mercado sigue activa. Encuentra a Elena.", 5f);
        RefreshHud();
    }

    private void NormalizeExistingSceneVisuals()
    {
        if (GetComponent<MarketLevelSettings>() != null)
            return;
        GameObject marcoObject = GameObject.Find("Marco");
        if (marcoObject != null)
        {
            marcoObject.SetActive(true);
            marcoObject.transform.position = new Vector3(Mathf.Clamp(marcoObject.transform.position.x, -10.8f, 10.8f), StreetY, -1f);
            SpriteRenderer marcoRenderer = marcoObject.GetComponent<SpriteRenderer>();
            if (marcoRenderer != null)
            {
                marcoRenderer.enabled = true;
                marcoRenderer.sortingLayerName = "Default";
                marcoRenderer.sortingOrder = 20;
                marcoRenderer.color = Color.white;
                Sprite marcoIdle = LoadSprite("LastRail/Modern/Characters/Marco/idle", Color.white);
                Sprite marcoWalkA = LoadSprite("LastRail/Modern/Characters/Marco/walk_a", Color.white);
                Sprite marcoWalkB = LoadSprite("LastRail/Modern/Characters/Marco/walk_b", Color.white);
                marcoRenderer.sprite = marcoIdle;
                PlaceSpriteOnStreet(marcoObject.transform, marcoRenderer, CharacterScale);
                player?.Initialize(marcoRenderer, marcoIdle, marcoWalkA, marcoWalkB);
                if (marcoRenderer.sprite != null)
                    marcoRenderer.sprite.texture.filterMode = FilterMode.Point;
            }
        }

        if (infected != null)
        {
            infected.gameObject.SetActive(true);
            SpriteRenderer infectedRenderer = infected.GetComponent<SpriteRenderer>();
            if (infectedRenderer != null)
            {
                Sprite idle = LoadSprite("LastRail/Modern/Enemies/Infected/idle", new Color(0.42f, 0.64f, 0.2f));
                Sprite walk = LoadSprite("LastRail/Modern/Enemies/Infected/walk", new Color(0.42f, 0.64f, 0.2f));
                infectedRenderer.sprite = idle;
                infectedRenderer.color = Color.white;
                infectedRenderer.sortingOrder = 8;
                PlaceSpriteOnStreet(infected.transform, infectedRenderer, 0.67f);
                infected.ConfigureVisual(infectedRenderer, idle, walk);
            }
        }

        if (npc != null)
        {
            npc.gameObject.SetActive(true);
            SpriteRenderer npcRenderer = npc.GetComponent<SpriteRenderer>();
            if (npcRenderer != null)
                PlaceSpriteOnStreet(npc, npcRenderer, CharacterScale);
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return;

        canvas.sortingOrder = 100;
        canvas.pixelPerfect = true;
        canvas.transform.localScale = Vector3.one;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        SetPanelLayout(canvas.transform, "Estado", new Vector2(18f, -18f), new Vector2(300f, 132f), new Vector2(0f, 1f));
        SetPanelLayout(canvas.transform, "Objetivo", new Vector2(-18f, -18f), new Vector2(360f, 88f), new Vector2(1f, 1f));
        SetPanelLayout(canvas.transform, "Inventario", new Vector2(0f, -18f), new Vector2(220f, 40f), new Vector2(0.5f, 1f));
        SetPanelLayout(canvas.transform, "Acción", new Vector2(0f, 66f), new Vector2(400f, 36f), new Vector2(0.5f, 0f));
        SetPanelLayout(canvas.transform, "Diálogo", new Vector2(0f, 14f), new Vector2(680f, 44f), new Vector2(0.5f, 0f));

        foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            text.fontSize = Mathf.Clamp(text.fontSize, 15, 22);
            text.fontStyle = FontStyles.Normal;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
        }
    }

    private static void PlaceSpriteOnStreet(Transform target, SpriteRenderer renderer, float scale)
    {
        target.localScale = Vector3.one * scale;
        if (renderer == null || renderer.sprite == null)
            return;

        Vector3 position = target.position;
        position.y = StreetY - renderer.sprite.bounds.min.y * scale;
        target.position = position;
    }

    private static void SetPanelLayout(Transform canvas, string objectName, Vector2 position, Vector2 size, Vector2 anchor)
    {
        Transform panel = canvas.Find(objectName);
        if (panel == null)
            return;

        RectTransform rect = panel.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        Image image = panel.GetComponent<Image>();
        if (image != null)
            image.color = new Color(0.012f, 0.02f, 0.028f, 0.88f);

        Outline outline = panel.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = new Color(0.2f, 0.78f, 0.92f, 0.58f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }

    private void ResolveSceneReferences()
    {
        player ??= LastRailScene.Find<PlayerController>(gameObject.scene);
        npc ??= LastRailScene.Named(gameObject.scene, "Elena - Médica")?.transform;
        infected ??= LastRailScene.Find<EnemyController>(gameObject.scene);
        cameraFollow ??= LastRailScene.Find<CameraFollow>(gameObject.scene);
        supplies = new List<SupplyPickup>(LastRailScene.All<SupplyPickup>(gameObject.scene));

        foreach (TMP_Text text in LastRailScene.All<TMP_Text>(gameObject.scene, true))
        {
            if (text.name.StartsWith("SALUD")) healthText ??= text;
            else if (text.name.StartsWith("COMBUSTIBLE")) fuelText ??= text;
            else if (text.name.StartsWith("CAJAS RECUPERADAS")) suppliesText ??= text;
            else if (text.name == "" || text.name == "Text") continue;
            else if (text.name == "OBJETIVO ACTUAL") objectiveText ??= text;
        }

        objectiveText ??= FindTextByParent("Objetivo");
        promptText ??= FindTextByParent("Acción");
        dialogueText ??= FindTextByParent("Diálogo");
    }

    private TMP_Text FindTextByParent(string parentName)
    {
        GameObject parent = LastRailScene.Named(gameObject.scene, parentName);
        if (parent == null)
            return null;
        TMP_Text[] texts = parent.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
            if (text.name != "OBJETIVO ACTUAL")
                return text;
        return texts.Length > 0 ? texts[0] : null;
    }

    public void BuildForEditor()
    {
        if (Application.isPlaying) return;
        supplies = new List<SupplyPickup>();
        BuildLevel();
        BuildHud();
    }

    private void Update()
    {
        if (leaving) return;
        if (IsDefeated)
        {
            if (LastRailUI.Pressed(Key.R)) SceneManager.LoadScene(gameObject.scene.name);
            return;
        }
        if (LastRailUI.Pressed(Key.Escape)) { LastRailCampaign.ToMenu(); return; }
        if (player == null || npc == null || promptText == null || dialogueText == null) return;
        if (player.transform.position.y < -12f) { TakeDamage(health); return; }

        bool pressedInteract = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool pressedAttack = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        float npcDistance = Vector2.Distance(player.transform.position, npc.position);
        SupplyPickup nearbySupply = FindNearbySupply();
        bool hasEnemyTarget = false;
        if (sceneEnemies != null)
            foreach (var enemy in sceneEnemies)
                if (enemy != null && !enemy.IsDefeated && Vector2.Distance(player.transform.position, enemy.transform.position) < 1.45f)
                { hasEnemyTarget = true; break; }

        attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);
            if (pressedAttack && hasEnemyTarget && attackCooldown <= 0f && MarketInteractionInput.TryConsume(true))
        {
            attackCooldown = 0.35f;
            player.BeginStrike(.20f,()=>{
            foreach (var enemy in sceneEnemies)
            {
                if (enemy == null || enemy.IsDefeated || Vector2.Distance(player.transform.position, enemy.transform.position) >= 1.45f) continue;
                enemy.ReceiveDamage(25f);
                SetDialogue(enemy.IsDefeated ? "INFECTADO DERROTADO" : "Golpe certero.", 1.4f);
            }
            });
        }

        if (missionStage == 3 && (trainExit ? Vector2.Distance(player.transform.position,trainExit.position) < 1.5f : Mathf.Abs(player.transform.position.x - TrainX) < 1.35f))
        {
            promptText.text = "E  Subir al Tren Fénix";
            if (pressedInteract && MarketInteractionInput.TryConsume(false))
            {
                player.GetComponent<V7ActorArt>()?.Pose("interact",.35f);
                leaving = true;
                LastRailCampaign.Depart(2, health, fuel, MechanicalParts, 1, 1, 1);
                return;
            }
        }
        else if (nearbySupply != null && missionStage >= 1)
        {
            promptText.text = "E  Recoger " + nearbySupply.name.ToLowerInvariant();
            if (pressedInteract && MarketInteractionInput.TryConsume(false))
            {
                player.GetComponent<V7ActorArt>()?.Pose("interact",.3f);
                Collect(nearbySupply);
            }
        }
        else if (npcDistance < 1.8f && (missionStage == 0 || missionStage == 2))
        {
            promptText.text = missionStage switch
            {
                0 => "E  Hablar con Elena",
                1 => "Elena: Reúne 3 suministros",
                2 => "E  Entregar suministros",
                _ => "Elena: El Tren Fénix puede partir"
            };

            if (pressedInteract && MarketInteractionInput.TryConsume(false))
            {
                if(missionStage==2)player.GetComponent<V7ActorArt>()?.Pose("interact",.35f);
                TalkToNpc();
            }
        }
        else
        {
            var interactive = MarketInteractive.FindNearby(player.transform.position, sceneInteractives);
            float distance = interactive != null ? Vector2.Distance(player.transform.position, interactive.transform.position) : float.PositiveInfinity;
            var mechanism = V3Mechanism.NearestUse(mechanisms, player.transform.position, ref distance);
            promptText.text = mechanism != null ? mechanism.Prompt : interactive != null ? "E  " + interactive.Label : string.Empty;
            if (pressedInteract && mechanism != null)
            {
                player.GetComponent<V7ActorArt>()?.Pose("interact",.3f);
                var message = mechanism.Use();
                if (message != null) SetDialogue(message, 6f);
            }
            else if (pressedInteract && interactive != null && MarketInteractionInput.TryConsume(false))
            {
                player.GetComponent<V7ActorArt>()?.Pose("interact",.3f);
                SetDialogue(interactive.Interact(this), 4f);
            }
        }

        bool showPrompt = !string.IsNullOrEmpty(promptText.text);
        promptText.gameObject.SetActive(showPrompt);
        if (actionPanel != null)
            actionPanel.gameObject.SetActive(showPrompt);

        float actualDistance = Mathf.Abs(player.transform.position.x - lastPlayerX);
        lastPlayerX = player.transform.position.x;
        if (player.IsMoving && fuel > 0f && actualDistance > 0.001f)
        {
            fuel = Mathf.Max(0f, fuel - Mathf.Min(actualDistance, 3.8f * Time.deltaTime) * 0.028f);
            RefreshHud();
        }

        if (dialogueTimer > 0f)
        {
            dialogueTimer -= Time.deltaTime;
            if (dialogueTimer <= 0f)
            {
                dialogueText.gameObject.SetActive(false);
                if (dialoguePanel != null)
                    dialoguePanel.gameObject.SetActive(false);
            }
        }
    }

    private void TalkToNpc()
    {
        Actor703.Talk(npc);
        if (missionStage == 0)
        {
            missionStage = 1;
            SetDialogue("Elena: Marco, el mercado quedó sin energía. Recupera 3 cajas y vuelve conmigo.", 6f);
        }
        else if (missionStage == 2)
        {
            missionStage = 3;
            fuel = Mathf.Min(100f, fuel + 25f);
            SetDialogue("MISIÓN COMPLETADA: Suministros para el Tren Fénix. Combustible +25.", 8f);
        }

        RefreshHud();
    }

    private void Collect(SupplyPickup supply)
    {
        if (supply == null || supply.Collected || !supply.gameObject.activeInHierarchy) return;
        supply.Collected = true;
        supply.gameObject.SetActive(false);
        collectedSupplies++;
        if (supply.Kind == SupplyKind.Food) health = Mathf.Min(100f, health + 8f);
        if (supply.Kind == SupplyKind.Medkit) health = Mathf.Min(100f, health + 25f);
        if (supply.Kind == SupplyKind.Fuel) fuel = Mathf.Min(100f, fuel + 20f);
        if (supply.Kind == SupplyKind.Parts) MechanicalParts++;
        SetDialogue("Suministros recuperados.", 2f);

        if (collectedSupplies >= 3 && missionStage == 1)
        {
            missionStage = 2;
            SetDialogue("Objetivo actualizado: regresa con Elena.", 4f);
        }

        RefreshHud();
    }

    private SupplyPickup FindNearbySupply()
    {
        SupplyPickup best = null;
        float bestDistance = 1.35f;
        foreach (SupplyPickup supply in supplies)
        {
            if (supply == null || supply.Collected || !supply.gameObject.activeSelf)
                continue;

            float distance = Vector2.Distance(player.transform.position, supply.transform.position);
            if (distance < bestDistance)
            {
                best = supply;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void BuildLevel()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            mainCamera = cameraObject.AddComponent<Camera>();
        }

        mainCamera.orthographic = true;
        mainCamera.orthographicSize = 6f;
        mainCamera.backgroundColor = new Color(0.035f, 0.055f, 0.075f);
        mainCamera.transform.position = new Vector3(0f, 0f, -10f);

        BuildDistantSkyline();
        BuildMarketTilemap();
        BuildFacadeModules();
        CreateRectangle("Colisión de calle", new Vector2(0f, StreetY - 0.3f), new Vector2(26f, 0.6f),
            Color.clear, true, -2);
        CreateRectangle("Límite izquierdo", new Vector2(-11.8f, -1f), new Vector2(0.4f, 7f),
            Color.clear, true, -2);
        CreateRectangle("Límite derecho", new Vector2(11.8f, -1f), new Vector2(0.4f, 7f),
            Color.clear, true, -2);

        CreateProp("Barricada oxidada", "LastRail/Modern/Props/road_barricade", new Vector2(1.75f, StreetY), 0.31f, true, 7);
        CreateProp("Montón de escombros", "LastRail/Modern/Props/rubble", new Vector2(7.75f, StreetY), 0.30f, true, 7);
        CreateProp("Zona de esporas", "LastRail/Modern/Props/spore_zone", new Vector2(10.35f, StreetY), 0.22f, false, 6);
        CreateProp("Basurero urbano", "LastRail/Modern/Environment/Props/dumpster", new Vector2(-9.2f, StreetY), 0.46f, false, 3);
        CreateProp("Parada abandonada", "LastRail/Modern/Environment/Props/bus_stop", new Vector2(-3.55f, StreetY), 0.48f, false, 2);
        CreateProp("Hidrante", "LastRail/Modern/Environment/Props/hydrant", new Vector2(3.1f, StreetY), 0.34f, false, 5);
        CreateProp("Máquina expendedora", "LastRail/Modern/Environment/Props/vending_machine", new Vector2(5.0f, StreetY), 0.39f, false, 3);
        CreateProp("Bolsas y residuos", "LastRail/Modern/Environment/Props/trash_pile", new Vector2(8.8f, StreetY), 0.37f, false, 4);
        CreateProp("Poste de servicio", "LastRail/Modern/Environment/Props/utility_pole", new Vector2(11.0f, StreetY), 0.52f, false, 1);

        GameObject playerObject = new("Marco");
        playerObject.transform.position = new Vector3(-5.15f, StreetY, 0f);
        SpriteRenderer playerRenderer = playerObject.AddComponent<SpriteRenderer>();
        playerRenderer.sortingOrder = 6;
        Sprite marcoIdle = LoadSprite("LastRail/Modern/Characters/Marco/idle", new Color(0.2f, 0.6f, 1f));
        Sprite marcoWalkA = LoadSprite("LastRail/Modern/Characters/Marco/walk_a", new Color(0.2f, 0.6f, 1f));
        Sprite marcoWalkB = LoadSprite("LastRail/Modern/Characters/Marco/walk_b", new Color(0.2f, 0.6f, 1f));
        playerRenderer.sprite = marcoIdle;
        PlaceSpriteOnStreet(playerObject.transform, playerRenderer, CharacterScale);

        Animator playerAnimator = playerObject.AddComponent<Animator>();
        playerAnimator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("LastRail/Modern/Animations/Marco");

        Rigidbody2D body = playerObject.AddComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.gravityScale = 3.2f;
        CapsuleCollider2D playerCollider = playerObject.AddComponent<CapsuleCollider2D>();
        playerCollider.size = new Vector2(0.48f, 1.25f);
        playerCollider.offset = new Vector2(0f, 0.52f);
        player = playerObject.AddComponent<PlayerController>();
        player.Initialize(playerRenderer, marcoIdle, marcoWalkA, marcoWalkB);

        cameraFollow = mainCamera.gameObject.GetComponent<CameraFollow>();
        if (cameraFollow == null)
            cameraFollow = mainCamera.gameObject.AddComponent<CameraFollow>();
        cameraFollow.Target = playerObject.transform;

        npc = CreateNpc(new Vector2(-7.15f, StreetY));
        GameObject infectedObject = new("Infectado");
        infectedObject.transform.position = new Vector3(6.15f, StreetY, 0f);
        SpriteRenderer infectedRenderer = infectedObject.AddComponent<SpriteRenderer>();
        Sprite infectedIdle = LoadSprite("LastRail/Modern/Enemies/Infected/idle", new Color(0.42f, 0.64f, 0.2f));
        Sprite infectedWalk = LoadSprite("LastRail/Modern/Enemies/Infected/walk", new Color(0.42f, 0.64f, 0.2f));
        infectedRenderer.sprite = infectedIdle;
        infectedRenderer.sortingOrder = 8;
        PlaceSpriteOnStreet(infectedObject.transform, infectedRenderer, 0.67f);
        BoxCollider2D infectedCollider = infectedObject.AddComponent<BoxCollider2D>();
        infectedCollider.size = new Vector2(0.62f, 0.7f);
        infectedCollider.offset = new Vector2(0f, 0.35f);
        infected = infectedObject.AddComponent<EnemyController>();
        infected.ConfigureVisual(infectedRenderer, infectedIdle, infectedWalk);
        infected.Initialize(player.transform, TakeDamage);
        CreateWorldLabel("INFECTADO", infectedObject.transform, new Vector2(0f, 1.78f), new Color(0.72f, 1f, 0.72f), 18);
        CreateSupply(new Vector2(-1.35f, StreetY));
        CreateSupply(new Vector2(4.1f, StreetY));
        CreateSupply(new Vector2(9.45f, StreetY));

        CreateWorldLabel("ELENA", npc, new Vector2(0f, 1.65f), new Color(0.65f, 1f, 0.82f), 18);
    }

    private static void BuildMarketTilemap()
    {
        GameObject gridObject = new("Escenario Tilemap");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;
        gridObject.transform.position = new Vector3(0f, StreetY - 1f, 0f);

        GameObject tilemapObject = new("Calle y banqueta");
        tilemapObject.transform.SetParent(gridObject.transform, false);
        Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = -1;

        Sprite sidewalkClean = LoadSprite("LastRail/Modern/Tiles/Market/sidewalk_clean", Color.gray);
        Sprite sidewalkCracked = LoadSprite("LastRail/Modern/Tiles/Market/sidewalk_cracked", Color.gray);
        Sprite asphaltClean = LoadSprite("LastRail/Modern/Tiles/Market/asphalt_clean", new Color(0.12f, 0.14f, 0.17f));
        Sprite asphaltCracked = LoadSprite("LastRail/Modern/Tiles/Market/asphalt_cracked", new Color(0.12f, 0.14f, 0.17f));
        Sprite asphaltMarked = LoadSprite("LastRail/Modern/Tiles/Market/asphalt_marked", new Color(0.12f, 0.14f, 0.17f));

        Tile sidewalkA = LoadTile("sidewalk_clean", sidewalkClean);
        Tile sidewalkB = LoadTile("sidewalk_cracked", sidewalkCracked);
        Tile roadA = LoadTile("asphalt_clean", asphaltClean);
        Tile roadB = LoadTile("asphalt_cracked", asphaltCracked);
        Tile roadMarked = LoadTile("asphalt_marked", asphaltMarked);

        for (int x = -13; x <= 12; x++)
        {
            tilemap.SetTile(new Vector3Int(x, 0, 0), x % 5 == 0 ? sidewalkB : sidewalkA);
            Tile roadTile = x % 7 == 0 ? roadMarked : (x % 4 == 0 ? roadB : roadA);
            tilemap.SetTile(new Vector3Int(x, -1, 0), roadTile);
            tilemap.SetTile(new Vector3Int(x, -2, 0), roadA);
        }

    }

    private static void BuildFacadeModules()
    {
        GameObject root = new("Fachadas modulares variadas");
        string[] modules =
        {
            "apartment_brick", "shop_blue", "pharmacy", "mechanic_shop",
            "boarded_store", "glass_office", "market_stall"
        };
        float[] centers = { -11.2f, -7.35f, -3.55f, 0.2f, 4.0f, 7.8f, 11.35f };
        float[] widths = { 4.2f, 3.75f, 3.8f, 3.85f, 3.8f, 3.85f, 4.2f };
        for (int i = 0; i < modules.Length; i++)
            CreateFacadeModule(root.transform, modules[i], centers[i], widths[i]);

        CreateWallDecoration(root.transform, "wall_ac", -6.8f, -0.6f, 0.28f, -6);
        CreateWallDecoration(root.transform, "hanging_sign", -2.8f, -1.4f, 0.34f, -5);
        CreateWallDecoration(root.transform, "fire_escape", 7.4f, -0.25f, 0.36f, -6);
        CreateWallDecoration(root.transform, "water_tank", 10.8f, 1.6f, 0.34f, -7);
    }

    private static void CreateFacadeModule(Transform parent, string spriteName, float centerX, float targetWidth)
    {
        Sprite sprite = LoadSprite($"LastRail/Modern/Environment/Facades/{spriteName}", new Color(0.18f, 0.2f, 0.22f));
        GameObject facade = new($"Fachada - {spriteName}");
        facade.transform.SetParent(parent, false);
        SpriteRenderer renderer = facade.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -8;
        if (sprite == null)
            return;
        float scale = targetWidth / Mathf.Max(0.01f, sprite.bounds.size.x);
        facade.transform.localScale = Vector3.one * scale;
        facade.transform.position = new Vector3(centerX, StreetY - sprite.bounds.min.y * scale + 0.08f, 3f);
    }

    private static void CreateWallDecoration(Transform parent, string spriteName, float x, float y, float scale, int order)
    {
        GameObject decoration = new($"Detalle - {spriteName}");
        decoration.transform.SetParent(parent, false);
        decoration.transform.position = new Vector3(x, y, 2f);
        decoration.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = decoration.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite($"LastRail/Modern/Environment/Props/{spriteName}", Color.white);
        renderer.sortingOrder = order;
    }

    private static Tile GetMarketTile(string name)
    {
        Sprite sprite = LoadSprite($"LastRail/Modern/Tiles/Market/{name}", new Color(0.25f, 0.28f, 0.3f));
        return LoadTile(name, sprite);
    }

    private static void CreateFacadeSection(Tilemap map, int startX, int width, int height, Tile wall,
        Tile damagedWall, Tile window, Tile brokenWindow, Tile entrance, Tile awning, Tile roof, int seed)
    {
        for (int x = startX; x < startX + width; x++)
        {
            for (int y = 1; y <= height; y++)
            {
                Tile selected = ((x + y + seed) % 7 == 0) ? damagedWall : wall;
                if (y > 1 && y < height && y % 2 == 1 && (x - startX) % 2 == 1)
                    selected = ((x + seed) % 4 == 0) ? brokenWindow : window;
                map.SetTile(new Vector3Int(x, y, 0), selected);
            }

            if ((x - startX) % 3 == 1)
                map.SetTile(new Vector3Int(x, 1, 0), entrance);
            else if ((x - startX) % 2 == 0)
                map.SetTile(new Vector3Int(x, 2, 0), awning);

            map.SetTile(new Vector3Int(x, height + 1, 0), roof);
        }
    }

    private static void BuildDistantSkyline()
    {
        Camera camera = Camera.main;
        Sprite background = LoadSprite("LastRail/Modern/Environment/Backgrounds/market_far_background_v2", Color.white);
        if (camera != null && background != null)
        {
            GameObject staticBackground = new("Fondo urbano lejano estático");
            staticBackground.transform.SetParent(camera.transform, false);
            staticBackground.transform.localPosition = new Vector3(0f, 0f, 15f);
            SpriteRenderer renderer = staticBackground.AddComponent<SpriteRenderer>();
            renderer.sprite = background;
            renderer.sortingOrder = -30;
            renderer.color = new Color(0.72f, 0.78f, 0.80f, 1f);
            float visibleHeight = camera.orthographicSize * 2f;
            float visibleWidth = visibleHeight * Mathf.Max(camera.aspect, 16f / 9f);
            float scale = Mathf.Max(visibleWidth / background.bounds.size.x, visibleHeight / background.bounds.size.y);
            staticBackground.transform.localScale = Vector3.one * scale;
            return;
        }

        GameObject skyline = new("Silueta urbana de respaldo");
        GameObject sky = CreateRectangle("Cielo construido", new Vector2(0f, 0.8f), new Vector2(30f, 14f),
            new Color(0.20f, 0.29f, 0.33f), false, -20);
        sky.transform.SetParent(skyline.transform, true);
        float[] heights = { 5.5f, 7.2f, 4.8f, 8.4f, 6.2f, 7.7f, 5.1f, 8.8f, 6.6f, 7.1f, 5.4f, 8.1f };
        for (int i = 0; i < heights.Length; i++)
        {
            float height = heights[i];
            float x = -12.1f + i * 2.2f;
            Color color = (i % 3) switch
            {
                0 => new Color(0.09f, 0.15f, 0.19f),
                1 => new Color(0.11f, 0.18f, 0.22f),
                _ => new Color(0.08f, 0.13f, 0.17f)
            };
            GameObject building = CreateRectangle($"Edificio distante {i + 1}",
                new Vector2(x, StreetY + height * 0.5f), new Vector2(2.15f, height), color, false, -15);
            building.transform.SetParent(skyline.transform, true);
        }
    }

    private static Tile LoadTile(string name, Sprite fallbackSprite)
    {
        Tile tile = Resources.Load<Tile>($"LastRail/Modern/Tiles/Market/TileAssets/{name}");
        if (tile != null)
            return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = fallbackSprite;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private Transform CreateNpc(Vector2 position)
    {
        GameObject root = new("Elena - Médica");
        root.transform.position = position;
        Sprite[] frames =
        {
            LoadSprite("LastRail/Modern/Characters/Elena/idle", new Color(0.9f, 0.5f, 0.8f)),
            LoadSprite("LastRail/Modern/Characters/Elena/step_a", new Color(0.9f, 0.5f, 0.8f)),
            LoadSprite("LastRail/Modern/Characters/Elena/step_b", new Color(0.9f, 0.5f, 0.8f))
        };
        if (frames[0] != null)
        {
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 6;
            PlaceSpriteOnStreet(root.transform, renderer, CharacterScale);
            NpcIdleAnimator animator = root.AddComponent<NpcIdleAnimator>();
            animator.Initialize(renderer, frames);
        }
        else
        {
            GameObject body = CreateRectangle("Elena provisional", Vector2.zero, new Vector2(0.72f, 1.8f),
                new Color(0.12f, 0.36f, 0.2f), false, 5);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        }
        return root.transform;
    }

    private void CreateSupply(Vector2 position)
    {
        string[] resourcePaths = { "LastRail/Modern/Props/food_supplies", "LastRail/Modern/Props/medical_kit", "LastRail/Modern/Props/fuel_can" };
        string[] names = { "Provisiones", "Botiquín", "Combustible" };
        int index = Mathf.Clamp(supplies.Count, 0, resourcePaths.Length - 1);
        GameObject supplyObject = new(names[index]);
        supplyObject.transform.position = position;
        Color supplyColor = index switch
        {
            0 => new Color(0.4f, 0.9f, 0.4f),
            1 => new Color(0.9f, 0.4f, 0.6f),
            _ => new Color(1f, 0.7f, 0.2f)
        };
        SpriteRenderer renderer = supplyObject.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(resourcePaths[index], supplyColor);
        renderer.sortingOrder = 9;
        PlaceSpriteOnStreet(supplyObject.transform, renderer, index == 0 ? 0.24f : 0.20f);
        supplyObject.transform.position += Vector3.down * 0.1f;

        GameObject markerObject = new("Marcador de recogida");
        markerObject.transform.SetParent(supplyObject.transform, false);
        markerObject.transform.localPosition = new Vector3(0f, -0.25f, 0f);
        markerObject.transform.localScale = Vector3.one * 1.15f;
        SpriteRenderer markerRenderer = markerObject.AddComponent<SpriteRenderer>();
        markerRenderer.sprite = LoadSprite("LastRail/Effects/pickup_marker", new Color(0.2f, 0.9f, 1f, 0.7f));
        markerRenderer.sortingOrder = 5;
        SupplyPickup supply = supplyObject.AddComponent<SupplyPickup>();
        supply.Initialize(renderer, markerRenderer);
        supplies.Add(supply);
        CreateWorldLabel(names[index].ToUpperInvariant(), supplyObject.transform, new Vector2(0f, 1.18f), Color.white, 15);
    }

    private static GameObject CreateProp(string name, string resourcePath, Vector2 position, float scale, bool collider, int sortingOrder, Color? tint = null)
    {
        GameObject prop = new(name);
        prop.transform.position = position;
        prop.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(resourcePath, tint);
        renderer.sortingOrder = sortingOrder;
        PlaceSpriteOnStreet(prop.transform, renderer, scale);
        prop.transform.position += Vector3.down * 0.1f;
        if (collider)
        {
            BoxCollider2D box = prop.AddComponent<BoxCollider2D>();
            if (renderer.sprite != null)
            {
                Vector2 spriteSize = renderer.sprite.bounds.size;
                box.size = new Vector2(spriteSize.x * 0.88f, spriteSize.y * 0.78f);
                box.offset = new Vector2(renderer.sprite.bounds.center.x, renderer.sprite.bounds.center.y - spriteSize.y * 0.08f);
            }
        }
        return prop;
    }


    private void BuildHud()
    {
        GameObject canvasObject = new("HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObject.transform.localScale = Vector3.one;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        CreateUiPanel(canvas.transform, "Estado", new Vector2(18, -18), new Vector2(300, 132), new Vector2(0, 1), new Color(0.15f, 0.78f, 0.92f));
        TMP_Text statusTitle = CreateUiText(canvas.transform, "MARCO  •  TREN FÉNIX", new Vector2(32, -22), new Vector2(252, 19), 14, TextAnchor.MiddleLeft);
        statusTitle.color = new Color(0.55f, 0.92f, 1f);
        healthText = CreateUiText(canvas.transform, "SALUD  100", new Vector2(32, -42), new Vector2(252, 22), 17, TextAnchor.MiddleLeft);
        healthText.color = Color.white;
        healthFill = CreateBar(canvas.transform, new Vector2(32, -65), new Vector2(252, 10), new Color(0.92f, 0.18f, 0.2f));
        fuelText = CreateUiText(canvas.transform, "COMBUSTIBLE  68", new Vector2(32, -82), new Vector2(252, 22), 16, TextAnchor.MiddleLeft);
        fuelText.color = new Color(0.5f, 0.8f, 1f);
        fuelFill = CreateBar(canvas.transform, new Vector2(32, -106), new Vector2(252, 10), new Color(1f, 0.65f, 0.1f));

        CreateUiPanel(canvas.transform, "Objetivo", new Vector2(-18, -18), new Vector2(360, 88), new Vector2(1, 1), new Color(1f, 0.68f, 0.18f));
        TMP_Text header = CreateUiText(canvas.transform, "OBJETIVO ACTUAL", new Vector2(-30, -24), new Vector2(318, 20), 14, TextAnchor.MiddleRight, new Vector2(1, 1));
        header.color = new Color(1f, 0.78f, 0.3f);
        objectiveText = CreateUiText(canvas.transform, "Habla con Elena junto al autobús", new Vector2(-30, -46), new Vector2(318, 34), 17, TextAnchor.UpperRight, new Vector2(1, 1));

        CreateUiPanel(canvas.transform, "Inventario", new Vector2(0, -18), new Vector2(220, 40), new Vector2(0.5f, 1), new Color(0.25f, 0.85f, 0.62f));
        suppliesText = CreateUiText(canvas.transform, "SUMINISTROS  0 / 3", new Vector2(0, -22), new Vector2(198, 26), 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 1));
        suppliesText.color = Color.white;
        actionPanel = CreateUiPanel(canvas.transform, "Acción", new Vector2(0, 66), new Vector2(400, 36), new Vector2(0.5f, 0), new Color(0.3f, 0.9f, 0.55f));
        promptText = CreateUiText(canvas.transform, string.Empty, new Vector2(0, 69), new Vector2(370, 26), 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0));
        promptText.color = new Color(0.8f, 1f, 0.8f);
        actionPanel.gameObject.SetActive(false);
        promptText.gameObject.SetActive(false);
        dialoguePanel = CreateUiPanel(canvas.transform, "Diálogo", new Vector2(0, 14), new Vector2(680, 44), new Vector2(0.5f, 0), new Color(1f, 0.68f, 0.18f));
        dialogueText = CreateUiText(canvas.transform, "RADIO: La Estación del Mercado sigue activa. Encuentra a Elena.", new Vector2(0, 18), new Vector2(646, 30), 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0));
        dialogueText.transform.SetAsLastSibling();
    }

    private void RefreshHud()
    {
        int h = Mathf.RoundToInt(health), f = Mathf.RoundToInt(fuel);
        if (h == lastHudHealth && f == lastHudFuel && collectedSupplies == lastHudSupplies && MechanicalParts == lastHudParts && missionStage == lastHudStage && IsDefeated == lastHudDefeated) return;
        lastHudHealth = h; lastHudFuel = f; lastHudSupplies = collectedSupplies; lastHudParts = MechanicalParts; lastHudStage = missionStage; lastHudDefeated = IsDefeated;
        if (healthText != null) healthText.text = $"SALUD  {Mathf.RoundToInt(health)}";
        if (fuelText != null) fuelText.text = $"COMBUSTIBLE  {Mathf.RoundToInt(fuel)}";
        if (suppliesText != null) suppliesText.text = $"SUMINISTROS {Mathf.Min(collectedSupplies, 3)} / 3" + (MechanicalParts > 0 ? $" · PIEZAS {MechanicalParts}" : "");
        if (healthFill != null) healthFill.fillAmount = health / 100f;
        if (fuelFill != null) fuelFill.fillAmount = fuel / 100f;
        if (objectiveText != null) objectiveText.text = IsDefeated ? "Marco ha caído" : missionStage switch
        {
            0 => "Habla con Elena en el mercado",
            1 => $"Recupera suministros ({collectedSupplies}/3)",
            2 => "Regresa con Elena",
            _ => "Misión cumplida. Tren Fénix al oeste (izquierda)"
        };
    }

    public int MechanicalParts { get; private set; }
    public bool AwardPart()
    {
        if (IsDefeated || leaving) return false;
        MechanicalParts++;
        RefreshHud();
        return true;
    }
    public bool SpendPart()
    {
        if (IsDefeated || MechanicalParts <= 0) return false;
        MechanicalParts--;
        health = Mathf.Min(100f, health + 30f);
        RefreshHud();
        return true;
    }

    public void V3Recover(float amount) { if (!IsDefeated && !leaving) { health = Mathf.Min(100f, health + Mathf.Max(0f, amount)); RefreshHud(); } }
    public void TakeDamage(float amount)
    {
        if (IsDefeated || leaving || amount <= 0f) return;
        health = Mathf.Max(0f, health - amount);
        if(player)player.GetComponent<V7ActorArt>()?.Pose("hurt",.28f);
        if (IsDefeated)
        {
            player?.SetControlEnabled(false);
            player?.GetComponent<V7ActorArt>()?.Pose("down",999f);
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (actionPanel != null) actionPanel.gameObject.SetActive(false);
            SetDialogue("Marco ha caído. Pulsa R para reintentar.", 0f);
        }
        else SetDialogue("Marco ha recibido daño.", 2f);
        RefreshHud();
    }

    private void OnGUI()
    {
        if (IsDefeated){LastRailUI.Defeat(() => SceneManager.LoadScene(gameObject.scene.name));return;}
        if(!presentationV7)return;
        var old=LastRailUI.Begin();
        LastRailUI.Expedition("Estación del Mercado",health,fuel,collectedSupplies,3,objectiveText?objectiveText.text:"",promptText?promptText.text:"",dialogueTimer>0&&dialogueText?dialogueText.text:"");
        LastRailUI.End(old);
    }

    private void SetDialogue(string message, float duration)
    {
        if (dialogueText == null)
            return;
        dialogueText.text = message;
        dialogueText.gameObject.SetActive(true);
        if (dialoguePanel != null)
            dialoguePanel.gameObject.SetActive(true);
        dialogueTimer = duration;
    }

    private static GameObject CreateRectangle(string name, Vector2 position, Vector2 size, Color color, bool collider, int sortingOrder)
    {
        GameObject rectangle = new(name);
        rectangle.transform.position = position;
        rectangle.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer renderer = rectangle.AddComponent<SpriteRenderer>();
        renderer.sprite = GetWhiteSprite();
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        if (collider)
            rectangle.AddComponent<BoxCollider2D>();
        return rectangle;
    }

    private static Sprite LoadSprite(string path, Color? tint = null)
    {
        if (string.IsNullOrEmpty(path))
            return GetColoredSprite(tint ?? Color.white);

        Sprite[] sprites = Resources.LoadAll<Sprite>(path);
        Sprite sprite = null;
        foreach (Sprite candidate in sprites)
        {
            if (sprite == null || candidate.rect.width * candidate.rect.height > sprite.rect.width * sprite.rect.height)
                sprite = candidate;
        }

        if (sprite != null && sprite.texture != null)
        {
            sprite.texture.filterMode = FilterMode.Point;
            return sprite;
        }

        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture != null)
        {
            texture.filterMode = FilterMode.Point;
            Sprite created = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
            created.name = "Runtime " + path;
            return created;
        }

        return GetColoredSprite(tint ?? Color.white);
    }

    private static Sprite GetColoredSprite(Color color)
    {
        if (coloredSprites.TryGetValue(color, out Sprite cached))
            return cached;

        Texture2D texture = new(16, 16, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[256];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Point;
        Sprite created = Sprite.Create(texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        created.name = "Runtime Color " + color;
        coloredSprites[color] = created;
        return created;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;

        whiteSprite = Resources.Load<Sprite>("LastRail/Generated/white_pixel");
        if (whiteSprite != null)
            return whiteSprite;

        whiteSprite = Sprite.Create(Texture2D.whiteTexture,
            new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
        whiteSprite.name = "Runtime White Pixel";
        return whiteSprite;
    }

    private static Sprite CreateKeyedSprite(Texture2D source, RectInt region, float pixelsPerUnit)
    {
        int x = Mathf.Clamp(region.x, 0, source.width - 1);
        int y = Mathf.Clamp(region.y, 0, source.height - 1);
        int width = Mathf.Min(region.width, source.width - x);
        int height = Mathf.Min(region.height, source.height - y);
        Color[] pixels = source.GetPixels(x, y, width, height);
        Color background = source.GetPixel(8, 8);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color pixel = pixels[i];
            float difference = Mathf.Abs(pixel.r - background.r) +
                               Mathf.Abs(pixel.g - background.g) +
                               Mathf.Abs(pixel.b - background.b);
            if (difference < 0.075f)
                pixels[i] = new Color(pixel.r, pixel.g, pixel.b, 0f);
        }

        Texture2D cropped = new(width, height, TextureFormat.RGBA32, false);
        cropped.name = "Elena Animation Frame";
        cropped.filterMode = FilterMode.Point;
        cropped.wrapMode = TextureWrapMode.Clamp;
        cropped.SetPixels(pixels);
        cropped.Apply();
        return Sprite.Create(cropped, new Rect(0, 0, width, height), new Vector2(0.5f, 0.02f), pixelsPerUnit);
    }

    private static void CreateWorldLabel(string value, Transform parent, Vector2 localPosition, Color color, int size = 20)
    {
        GameObject labelObject = new(value + " Label");
        if (parent != null)
            labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = localPosition;
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.text = value;
        label.font = LoadUiFont();
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.enableAutoSizing = false;
        label.rectTransform.sizeDelta = new Vector2(5f, 0.8f);
        label.transform.localScale = Vector3.one * 0.055f;
        labelObject.GetComponent<MeshRenderer>().sortingOrder = 10;
    }

    private static Image CreateUiPanel(Transform parent, string name, Vector2 anchoredPosition, Vector2 size,
        Vector2 anchor, Color? accentColor = null)
    {
        GameObject panelObject = new(name, typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(parent, false);
        RectTransform rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        Image image = panelObject.GetComponent<Image>();
        image.color = new Color(0.012f, 0.02f, 0.028f, 0.88f);
        Outline border = panelObject.AddComponent<Outline>();
        Color accent = accentColor ?? new Color(0.2f, 0.78f, 0.92f);
        border.effectColor = new Color(accent.r, accent.g, accent.b, 0.58f);
        border.effectDistance = new Vector2(1f, -1f);
        Shadow shadow = panelObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(2f, -2f);

        GameObject accentObject = new("Acento", typeof(RectTransform), typeof(Image));
        accentObject.transform.SetParent(panelObject.transform, false);
        RectTransform accentRect = accentObject.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 3f);
        accentObject.GetComponent<Image>().color = new Color(accent.r, accent.g, accent.b, 0.9f);
        return image;
    }

    private static TMP_Text CreateUiText(Transform parent, string value, Vector2 anchoredPosition, Vector2 size,
        int fontSize, TextAnchor alignment, Vector2? anchorOverride = null)
    {
        Vector2 anchor = anchorOverride ?? new Vector2(0, 1);
        GameObject textObject = new(value, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.text = value;
        text.font = LoadUiFont();
        text.fontSize = fontSize;
        text.alignment = alignment switch
        {
            TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
            TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            _ => TextAlignmentOptions.Center
        };
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.outlineColor = new Color32(0, 0, 0, 220);
        text.outlineWidth = 0.18f;
        return text;
    }

    private static TMP_FontAsset LoadUiFont()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("LastRail/UI/LastRailFont");
        return font != null ? font : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }

    private static Image CreateBar(Transform parent, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject backgroundObject = new("Barra fondo", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(parent, false);
        RectTransform bgRect = backgroundObject.GetComponent<RectTransform>();
        bgRect.anchorMin = bgRect.anchorMax = bgRect.pivot = new Vector2(0, 1);
        bgRect.anchoredPosition = anchoredPosition;
        bgRect.sizeDelta = size;
        backgroundObject.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.12f, 1f);
        Outline border = backgroundObject.AddComponent<Outline>();
        border.effectColor = new Color(0f, 0f, 0f, 0.95f);
        border.effectDistance = new Vector2(2f, -2f);

        GameObject fillObject = new("Barra valor", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(backgroundObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        Image fill = fillObject.GetComponent<Image>();
        fill.color = color;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        return fill;
    }
}
