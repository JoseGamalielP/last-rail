using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MarketLevelUpgrade
{
    private const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    private const string Root = "Assets/Level1";
    private const string Catalog = "Assets/Art/Catalog/Frames/";
    private const float Ground = -4.35f;

    static MarketLevelUpgrade() { EditorApplication.update += Poll; }

    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Tools/market-upgrade.request")) return;
        File.Delete("Tools/market-upgrade.request");
        try { Upgrade(); }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Library/MarketUpgrade-error.txt", e.ToString()); }
    }

    [MenuItem("LAST RAIL/Ampliar mercado conservando escena")]
    public static void Upgrade()
    {
        var scene = MarketSceneSafety.OpenPreservingChanges();
        if (Object.FindFirstObjectByType<MarketLevelSettings>() != null) return;
        Directory.CreateDirectory(Root + "/Animations");
        Directory.CreateDirectory(Root + "/Prefabs");
        AssetDatabase.Refresh();
        Object.FindFirstObjectByType<LastRailPrototype>().gameObject.AddComponent<MarketLevelSettings>();

        var marco = GameObject.Find("Marco");
        var idle = Sprite("Characters/marco/profile_idle");
        var walk = new[] { Sprite("Characters/marco/walk_a"), Sprite("Characters/marco/walk_b"), Sprite("Characters/marco/walk_c") };
        SetVisual(marco, idle, 1.25f);
        var controller = Controller("Marco", new[] { "Idle", "Walk", "Jump" }, new[] { new[] { idle }, walk, new[] { walk[1] } });
        if (!controller.parameters.Any(p => p.name == "Speed")) controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        if (!controller.parameters.Any(p => p.name == "Grounded")) controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
        Transition(states[0], states[1], "Speed", AnimatorConditionMode.Greater, 0.05f);
        Transition(states[1], states[0], "Speed", AnimatorConditionMode.Less, 0.05f);
        Transition(states[0], states[2], "Grounded", AnimatorConditionMode.IfNot);
        Transition(states[1], states[2], "Grounded", AnimatorConditionMode.IfNot);
        Transition(states[2], states[0], "Grounded", AnimatorConditionMode.If);
        marco.GetComponent<Animator>().runtimeAnimatorController = controller;
        marco.GetComponent<PlayerController>().Initialize(marco.GetComponent<SpriteRenderer>(), idle, walk[0], walk[1]);
        FitCollider(marco, 0.43f, 1.17f);
        marco.GetComponent<Rigidbody2D>().collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        marco.GetComponent<Rigidbody2D>().interpolation = RigidbodyInterpolation2D.Interpolate;

        var elena = GameObject.Find("Elena - Médica");
        var elenaIdle = Sprite("Characters/elena/profile_idle");
        SetVisual(elena, elenaIdle, 1.25f);
        elena.GetComponent<NpcIdleAnimator>().Initialize(elena.GetComponent<SpriteRenderer>(), new[] { elenaIdle, Sprite("Characters/elena/walk_a"), elenaIdle });

        var enemy = GameObject.Find("Infectado");
        var enemyIdle = Sprite("Enemies/infected_walker/profile_idle");
        SetVisual(enemy, enemyIdle, 1.2f);
        enemy.GetComponent<EnemyController>().ConfigureVisual(enemy.GetComponent<SpriteRenderer>(), enemyIdle, Sprite("Enemies/infected_walker/walk"));
        var enemyAnimator = enemy.AddComponent<Animator>();
        enemyAnimator.runtimeAnimatorController = Controller("Infected", new[] { "Idle", "Walk", "Attack", "Hurt", "Defeated" }, new[] {
            new[] { enemyIdle }, new[] { enemyIdle, Sprite("Enemies/infected_walker/walk") },
            new[] { Sprite("Enemies/infected_walker/attack_a"), Sprite("Enemies/infected_walker/attack_b") },
            new[] { Sprite("Enemies/infected_walker/hurt") }, new[] { Sprite("Enemies/infected_walker/defeated") } });
        FitCollider(enemy, 0.43f, 0.9f);
        var enemyBody = enemy.AddComponent<Rigidbody2D>();
        enemyBody.bodyType = RigidbodyType2D.Kinematic;
        enemyBody.useFullKinematicContacts = true;
        enemyBody.interpolation = RigidbodyInterpolation2D.Interpolate;

        foreach (var item in Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None))
        {
            item.Kind = item.name == "Botiquín" ? SupplyKind.Medkit : item.name == "Combustible" ? SupplyKind.Fuel : SupplyKind.Food;
            string resource = item.Kind == SupplyKind.Medkit ? "medical_kit" : item.Kind == SupplyKind.Fuel ? "fuel_can" : "food_supplies";
            SetVisual(item.gameObject, Sprite("ObstaclesAndPickups/" + resource), 0.48f);
        }
        var parts = Prop("Piezas mecánicas", "ObstaclesAndPickups/mechanical_parts", -9.6f, 0.45f);
        parts.AddComponent<SupplyPickup>().Kind = SupplyKind.Parts;
        Label(parts, "PIEZAS", 0.7f);

        SetVisual(GameObject.Find("Barricada oxidada"), Sprite("ObstaclesAndPickups/road_barricade"), 0.55f);
        FitCollider(GameObject.Find("Barricada oxidada"), 1.35f, 0.48f);
        SetVisual(GameObject.Find("Montón de escombros"), Sprite("ObstaclesAndPickups/rubble"), 0.4f);
        FitCollider(GameObject.Find("Montón de escombros"), 1.3f, 0.34f);
        var spores = GameObject.Find("Zona de esporas");
        SetVisual(spores, Sprite("ObstaclesAndPickups/spore_zone"), 0.45f);
        FitCollider(spores, 0.9f, 0.32f);
        spores.GetComponent<Collider2D>().isTrigger = true;
        spores.AddComponent<SporeHazard>();

        Interactive("Generador", "generator", -11f, 0.85f, MarketInteraction.Generator);
        Interactive("Radio", "radio_station", -4.2f, 0.7f, MarketInteraction.Radio);
        Interactive("Mapa de ruta", "route_map", -2.7f, 0.8f, MarketInteraction.Map);
        Interactive("Banco de trabajo", "workbench", 12.6f, 0.8f, MarketInteraction.Workbench);
        var door = Interactive("Puerta bloqueada", "powered_locked_door", 14.5f, 1.8f, MarketInteraction.Door);
        FitCollider(door, 0.5f, 1.8f);

        var tilemap = Object.FindFirstObjectByType<Tilemap>();
        for (int x = -17; x < 18; x++)
            for (int y = -2; y <= 0; y++)
                if (!tilemap.HasTile(new Vector3Int(x, y, 0)))
                    tilemap.SetTile(new Vector3Int(x, y, 0), tilemap.GetTile(new Vector3Int(x % 10, y, 0)));
        GameObject.Find("Colisión de calle").transform.localScale = new Vector3(36, 0.6f, 1);
        GameObject.Find("Límite izquierdo").transform.position = new Vector3(-16.8f, -1, 0);
        GameObject.Find("Límite derecho").transform.position = new Vector3(17.8f, -1, 0);
        var camera = Camera.main;
        camera.orthographicSize = 5.5f;
        camera.transform.position = new Vector3(-3, -0.6f, -10);
        var follow = camera.GetComponent<CameraFollow>();
        follow.MinX = -7f; follow.MaxX = 8f; follow.CenterY = -0.6f;
        // Continue the original backdrop behind the extended sidewalk.
        var background = GameObject.Find("Estación del Mercado - Boceto");
        foreach (float direction in new[] { -1f, 1f })
        {
            var extension = Object.Instantiate(background);
            extension.name = "Fondo extensión " + direction;
            extension.transform.position += Vector3.right * background.GetComponent<SpriteRenderer>().bounds.size.x * direction;
        }
        LayoutHud();
        foreach (var obj in new[] { marco, elena, enemy, parts, spores, GameObject.Find("Barricada oxidada"), GameObject.Find("Montón de escombros") }
            .Concat(Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Select(s => s.gameObject))
            .Concat(Object.FindObjectsByType<MarketInteractive>(FindObjectsSortMode.None).Select(s => s.gameObject)).Distinct())
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(obj, Root + "/Prefabs/" + obj.name + ".prefab", InteractionMode.AutomatedAction);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Library/MarketUpgrade-complete.txt", "Scene upgraded " + DateTime.Now);
        Debug.Log("LAST RAIL: mercado ampliado, catálogo y prefabs integrados.");
    }

    private static Sprite Sprite(string relative)
    {
        string path = Catalog + relative + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new FileNotFoundException(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(0.5f, 0);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void SetVisual(GameObject obj, Sprite sprite, float height)
    {
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.white;
        obj.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        obj.transform.position = new Vector3(obj.transform.position.x, Ground, 0);
        foreach (var text in obj.GetComponentsInChildren<TMP_Text>())
        {
            text.transform.localScale = Vector3.one * (0.055f / obj.transform.localScale.x);
            text.transform.localPosition = new Vector3(0, (height + 0.22f) / obj.transform.localScale.x, 0);
            text.rectTransform.sizeDelta = new Vector2(40, 4);
        }
    }

    private static void FitCollider(GameObject obj, float width, float height)
    {
        float scale = obj.transform.localScale.x;
        if (obj.TryGetComponent<CapsuleCollider2D>(out var capsule))
        { capsule.size = new Vector2(width, height) / scale; capsule.offset = new Vector2(0, height / 2) / scale; }
        else
        {
            var box = obj.GetComponent<BoxCollider2D>();
            if (box == null) box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height) / scale; box.offset = new Vector2(0, height / 2) / scale;
        }
    }

    private static GameObject Prop(string name, string sprite, float x, float height)
    {
        var obj = new GameObject(name);
        obj.transform.position = new Vector3(x, Ground, 0);
        obj.AddComponent<SpriteRenderer>().sortingOrder = 7;
        SetVisual(obj, Sprite(sprite), height);
        return obj;
    }

    private static GameObject Interactive(string name, string sprite, float x, float height, MarketInteraction kind)
    {
        var obj = Prop(name, "Interactives/" + sprite, x, height);
        var interactive = obj.AddComponent<MarketInteractive>();
        interactive.Kind = kind; interactive.Label = name;
        Label(obj, name.ToUpperInvariant(), height + 0.22f);
        return obj;
    }

    private static void Label(GameObject parent, string value, float height)
    {
        var obj = new GameObject("Indicador TMP");
        obj.transform.SetParent(parent.transform, false);
        obj.transform.localPosition = Vector3.up * height / parent.transform.localScale.x;
        obj.transform.localScale = Vector3.one * 0.055f / parent.transform.localScale.x;
        var text = obj.AddComponent<TextMeshPro>();
        text.text = value; text.fontSize = 12; text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(40, 4);
        obj.GetComponent<MeshRenderer>().sortingOrder = 30;
    }

    private static AnimatorController Controller(string name, string[] states, Sprite[][] frames)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "/Animations/" + name + ".controller");
        if (existing != null) return existing;
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Root + "/Animations/" + name + ".controller");
        for (int i = 0; i < states.Length; i++)
        {
            var clip = new AnimationClip { name = name + "_" + states[i], frameRate = 6 };
            var keys = new ObjectReferenceKeyframe[frames[i].Length + 1];
            for (int j = 0; j < keys.Length; j++) keys[j] = new ObjectReferenceKeyframe { time = j / 6f, value = frames[i][j % frames[i].Length] };
            AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" }, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = states[i] == "Walk" || states[i] == "Idle";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Root + "/Animations/" + clip.name + ".anim");
            var state = controller.layers[0].stateMachine.AddState(states[i]);
            state.motion = clip;
            if (i == 0) controller.layers[0].stateMachine.defaultState = state;
        }
        return controller;
    }

    private static void Transition(AnimatorState from, AnimatorState to, string parameter, AnimatorConditionMode mode, float threshold = 0)
    {
        if (from.transitions.Any(t => t.destinationState == to)) return;
        var transition = from.AddTransition(to);
        transition.hasExitTime = false; transition.duration = 0;
        transition.AddCondition(mode, threshold, parameter);
    }

    private static void LayoutHud()
    {
        foreach (var image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (new[] { "Estado", "Objetivo", "Inventario", "Acción", "Diálogo" }.Contains(image.name))
                image.color = new Color(0.015f, 0.035f, 0.045f, 0.88f);
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (text is TextMeshProUGUI)
            {
                text.enableAutoSizing = true; text.fontSizeMin = 12; text.fontSizeMax = text.fontSize;
                text.overflowMode = TextOverflowModes.Ellipsis;
            }
        // Dialogue occupies road space; the interaction hint sits above the characters.
        var canvas = Object.FindFirstObjectByType<Canvas>();
        foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == "Acción" || (rect.GetComponent<TMP_Text>() != null && rect.anchorMin.y == 0 && rect.anchoredPosition.y > 60))
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 172);
        }
    }
}
