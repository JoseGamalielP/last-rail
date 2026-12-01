using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// One explicit, backed-up repair of existing objects. No scene generation on load or Play.
[InitializeOnLoad]
public static class MarketSceneRepair
{
    private const float Ground = -4.35f;
    private const string Catalog = "Assets/Art/Catalog/Frames/";
    static MarketSceneRepair() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Tools/market-repair.request")) return;
        File.Delete("Tools/market-repair.request");
        try { Repair(); }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Validation/RepairFailure.txt", e.ToString()); }
    }

    [MenuItem("LAST RAIL/Reparación/Reparar objetos existentes (con respaldo)")]
    public static void Repair()
    {
        var scene = MarketSceneSafety.OpenPreservingChanges();
        var game = Object.FindFirstObjectByType<LastRailPrototype>();
        if (game.GetComponent<MarketLevelSettings>() != null)
            throw new InvalidOperationException("La escena ya tiene una integración. Usa el Inspector; esta reparación no se reaplica sobre cambios manuales.");
        Undo.RegisterFullObjectHierarchyUndo(game.gameObject, "Reparar mercado");
        if (game.GetComponent<MarketLevelSettings>() == null) game.gameObject.AddComponent<MarketLevelSettings>();
        var player = Object.FindFirstObjectByType<PlayerController>();
        var enemy = Object.FindFirstObjectByType<EnemyController>();
        var elena = Object.FindFirstObjectByType<NpcIdleAnimator>();
        PrepareFrames("Characters/marco", 1.25f);
        PrepareFrames("Characters/elena", 1.25f);
        PrepareFrames("Enemies/infected_walker", 1.22f);
        Visual(player.gameObject, Sprite("Characters/marco/profile_idle"));
        player.Initialize(player.GetComponent<SpriteRenderer>(), Sprite("Characters/marco/profile_idle"), Sprite("Characters/marco/walk_a"), Sprite("Characters/marco/profile_idle"));
        player.GetComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Level1/Animations/Marco.controller");
        SetLeftFacing(player);
        Fit(player.gameObject, 0.43f, 1.2f);
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Level1/MarcoMovement.physicsMaterial2D");
        player.GetComponent<Collider2D>().sharedMaterial = material;
        ConfigureBody(player.GetComponent<Rigidbody2D>());
        Visual(elena.gameObject, Sprite("Characters/elena/profile_idle"));
        // The available walk pose is not a breathing pose. Keep the idle pose steady.
        elena.Initialize(elena.GetComponent<SpriteRenderer>(), new[] { Sprite("Characters/elena/profile_idle") });
        Visual(enemy.gameObject, Sprite("Enemies/infected_walker/profile_idle"));
        enemy.ConfigureVisual(enemy.GetComponent<SpriteRenderer>(), Sprite("Enemies/infected_walker/profile_idle"), Sprite("Enemies/infected_walker/walk"));
        SetLeftFacing(enemy);
        Fit(enemy.gameObject, 0.43f, 1.12f);
        ConfigureBody(GetOrAdd<Rigidbody2D>(enemy.gameObject));
        enemy.GetComponent<Collider2D>().sharedMaterial = material;
        GetOrAdd<Animator>(enemy.gameObject).runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Level1/Animations/Infected.controller");
        foreach (var pickup in Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None))
        {
            pickup.Kind = pickup.name == "Botiquín" ? SupplyKind.Medkit : pickup.name == "Combustible" ? SupplyKind.Fuel : SupplyKind.Food;
            Align(pickup.GetComponent<SpriteRenderer>(), Ground + 0.06f, 0.42f);
            var marker = pickup.transform.Find("Marcador de recogida");
            if (marker != null) marker.gameObject.SetActive(false); // Existing marker is a large opaque sprite; the TMP label and E prompt replace it.
        }
        foreach (string name in new[] { "Barricada oxidada", "Montón de escombros" })
        {
            var obj = GameObject.Find(name);
            var sr = obj.GetComponent<SpriteRenderer>();
            Align(sr, Ground, name.StartsWith("Barricada") ? 0.55f : 0.38f);
            var box = obj.GetComponent<BoxCollider2D>();
            box.size = new Vector2(sr.sprite.bounds.size.x * 0.9f, sr.sprite.bounds.size.y * 0.88f);
            box.offset = new Vector2(sr.sprite.bounds.center.x, sr.sprite.bounds.min.y + box.size.y / 2);
            box.sharedMaterial = material;
        }
        var spores = GameObject.Find("Zona de esporas");
        Align(spores.GetComponent<SpriteRenderer>(), Ground, 0.32f);
        var hazardCollider = GetOrAdd<BoxCollider2D>(spores);
        hazardCollider.size = spores.GetComponent<SpriteRenderer>().sprite.bounds.size;
        hazardCollider.offset = spores.GetComponent<SpriteRenderer>().sprite.bounds.center;
        hazardCollider.isTrigger = true;
        GetOrAdd<SporeHazard>(spores);
        RepairEnvironment();
        RepairTilemap();
        RepairHud(game);
        Organize();
        foreach (var label in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var parent = label.transform.parent;
            var sr = parent.GetComponent<SpriteRenderer>();
            if (sr == null) continue;
            label.transform.position = new Vector3(sr.bounds.center.x, sr.bounds.max.y + 0.22f, 0);
            label.transform.localScale = Vector3.one / parent.lossyScale.x;
            label.rectTransform.sizeDelta = new Vector2(3f, 0.4f);
            label.fontSize = 2.4f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.GetComponent<Renderer>().sortingLayerName = "WorldUI";
        }
        var camera = Camera.main;
        camera.orthographicSize = 5.5f;
        camera.transform.position = new Vector3(-3f, -0.6f, -10);
        var follow = camera.GetComponent<CameraFollow>();
        follow.MinX = -13; follow.MaxX = 13; follow.CenterY = -0.6f;
        follow.LevelLeft = -13; follow.LevelRight = 13;
        follow.FarBackground = camera.GetComponentInChildren<SpriteRenderer>();
        var far = follow.FarBackground;
        far.transform.localPosition = new Vector3(0, 0, 15);
        far.transform.localScale = Vector3.one * Mathf.Max(11f / far.sprite.bounds.size.y, (11f * 16 / 9) / far.sprite.bounds.size.x);
        foreach (var obj in new[] { player.gameObject, elena.gameObject, enemy.gameObject, GameObject.Find("Barricada oxidada"), GameObject.Find("Montón de escombros"), spores }
            .Concat(Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Select(s => s.gameObject)))
            PrefabUtility.SaveAsPrefabAssetAndConnect(obj, "Assets/Level1/Prefabs/" + obj.name + ".prefab", InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        SceneView.lastActiveSceneView?.LookAt(new Vector3(0, -1.5f, 0), Quaternion.identity, 14f, true, true);
        MarketRepairAudit.Audit();
        File.WriteAllText("Validation/Repair.txt", "Existing scene repaired " + DateTime.Now.ToString("O"));
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        var component = obj.GetComponent<T>();
        return component != null ? component : obj.AddComponent<T>();
    }
    private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Catalog + name + ".png");
    private static void SetLeftFacing(Component c)
    {
        var so = new SerializedObject(c); so.FindProperty("spriteFacesLeft").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void PrepareFrames(string folder, float height)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Catalog + folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.spritePixelsPerUnit = Path.GetFileNameWithoutExtension(path) == "defeated"
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(Catalog + folder + "/profile_idle.png").height / height
                : texture.height / height;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter; settings.spritePivot = new Vector2(0.5f, 0);
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
        }
    }
    private static void Visual(GameObject obj, Sprite sprite)
    {
        obj.GetComponent<SpriteRenderer>().sprite = sprite;
        obj.transform.localScale = Vector3.one;
        obj.transform.position = new Vector3(obj.transform.position.x, Ground - sprite.bounds.min.y, 0);
    }
    private static void Align(SpriteRenderer sr, float bottom, float height)
    {
        sr.transform.localScale = Vector3.one * height / sr.sprite.bounds.size.y;
        sr.transform.position += Vector3.up * (bottom - sr.bounds.min.y);
    }
    private static void Fit(GameObject obj, float width, float height)
    {
        if (obj.TryGetComponent<CapsuleCollider2D>(out var capsule)) { capsule.size = new Vector2(width, height); capsule.offset = Vector2.up * height / 2; }
        else { var box = GetOrAdd<BoxCollider2D>(obj); box.size = new Vector2(width, height); box.offset = Vector2.up * height / 2; }
    }
    private static void ConfigureBody(Rigidbody2D body)
    {
        body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 3.2f;
        body.freezeRotation = true; body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private static void RepairEnvironment()
    {
        var facades = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Fachada -")).OrderBy(r => r.transform.position.x).ToArray();
        foreach (var facade in facades) facade.transform.position += Vector3.up * (Ground - facade.bounds.min.y);
        // Seven unique modules already cover the street. Close the small seams without replacing art.
        for (int i = 1; i < facades.Length; i++)
        {
            float gap = facades[i].bounds.min.x - facades[i - 1].bounds.max.x;
            if (gap > 0) facades[i].transform.position -= Vector3.right * (gap + 0.015f);
        }
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => AssetDatabase.GetAssetPath(r.sprite).Contains("Environment/Props")))
        {
            if (sr.name.StartsWith("Detalle"))
            {
                var facade = facades.OrderBy(f => Mathf.Abs(f.transform.position.x - sr.transform.position.x)).First();
                if (sr.name.Contains("water_tank")) AlignRoof(sr, facade);
                if (sr.name.Contains("fire_escape")) sr.transform.position += Vector3.up * (facade.bounds.max.y - 0.08f - sr.bounds.max.y);
                continue;
            }
            float height = sr.name == "Poste de servicio" ? 2.8f : sr.name == "Hidrante" ? 0.48f : sr.bounds.size.y;
            Align(sr, Ground, height);
        }
    }

    public static void AlignRoof(SpriteRenderer prop, SpriteRenderer facade)
    {
        // Sprite bounds include transparent padding; sample the actual roof at the prop's X.
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            ImageConversion.LoadImage(texture, File.ReadAllBytes(AssetDatabase.GetAssetPath(facade.sprite)));
            Rect rect = facade.sprite.rect;
            Vector3 local = facade.transform.InverseTransformPoint(prop.bounds.center);
            int x = Mathf.Clamp(Mathf.RoundToInt(rect.x + facade.sprite.pivot.x + local.x * facade.sprite.pixelsPerUnit), (int)rect.xMin, (int)rect.xMax - 1);
            for (int y = (int)rect.yMax - 1; y >= rect.yMin; y--)
            {
                if (texture.GetPixel(x, y).a < 0.5f) continue;
                float localY = (y - rect.y - facade.sprite.pivot.y) / facade.sprite.pixelsPerUnit;
                float roofY = facade.transform.TransformPoint(new Vector3(local.x, localY, 0)).y;
                prop.transform.position += Vector3.up * (roofY - 0.03f - prop.bounds.min.y);
                break;
            }
        }
        finally { Object.DestroyImmediate(texture); }
    }

    private static void RepairTilemap()
    {
        var map = Object.FindFirstObjectByType<Tilemap>();
        var used = new TileBase[map.GetUsedTilesCount()]; map.GetUsedTilesNonAlloc(used);
        foreach (var tile in used.OfType<Tile>()) { tile.colliderType = Tile.ColliderType.Grid; EditorUtility.SetDirty(tile); }
        GetOrAdd<Rigidbody2D>(map.gameObject).bodyType = RigidbodyType2D.Static;
        var composite = GetOrAdd<CompositeCollider2D>(map.gameObject);
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        var collider = GetOrAdd<TilemapCollider2D>(map.gameObject);
        collider.compositeOperation = Collider2D.CompositeOperation.Merge;
        map.RefreshAllTiles(); collider.ProcessTilemapChanges();
        // Preserve the old helper, but only the painted Tilemap supplies ground collision.
        GameObject.Find("Colisión de calle").SetActive(false);
        const string folder = "Assets/Level1/Tilemaps";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Level1", "Tilemaps");
        const string palettePath = folder + "/Mercado.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) == null)
        {
            GridPaletteUtility.CreateNewPalette(folder, "Mercado", GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Manual, Vector3.one, GridLayout.CellSwizzle.XYZ);
            var palette = PrefabUtility.LoadPrefabContents(palettePath);
            try
            {
                var tiles = AssetDatabase.FindAssets("t:Tile", new[] { "Assets/Resources/LastRail/Modern/Tiles/Market/TileAssets" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<Tile>).ToArray();
                var paletteMap = palette.GetComponentInChildren<Tilemap>();
                for (int i = 0; i < tiles.Length; i++) paletteMap.SetTile(new Vector3Int(i % 5, -(i / 5), 0), tiles[i]);
                PrefabUtility.SaveAsPrefabAsset(palette, palettePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(palette); }
        }
    }

    private static void Organize()
    {
        string[] layers = { "BackgroundFar", "BackgroundMid", "Buildings", "Street", "PropsBack", "Characters", "PropsFront", "Effects", "WorldUI", "UI" };
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var sorting = tags.FindProperty("m_SortingLayers");
        for (int i = 0; i < layers.Length; i++)
        {
            if (SortingLayer.layers.Any(l => l.name == layers[i])) continue;
            int index = sorting.arraySize; sorting.InsertArrayElementAtIndex(index);
            var item = sorting.GetArrayElementAtIndex(index); item.FindPropertyRelative("name").stringValue = layers[i];
            item.FindPropertyRelative("uniqueID").intValue = 170001 + i;
        }
        tags.ApplyModifiedPropertiesWithoutUndo();
        var characters = new GameObject("Personajes").transform;
        var props = new GameObject("Objetos urbanos").transform;
        var gameplay = new GameObject("Obstáculos y suministros").transform;
        var physics = new GameObject("Límites físicos").transform;
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.transform.IsChildOf(Camera.main.transform)) sr.sortingLayerName = "BackgroundFar";
            else if (sr.name.StartsWith("Fachada") || sr.name.StartsWith("Detalle")) sr.sortingLayerName = "Buildings";
            else if (sr.GetComponent<PlayerController>() || sr.GetComponent<EnemyController>() || sr.GetComponent<NpcIdleAnimator>()) { sr.sortingLayerName = "Characters"; sr.transform.SetParent(characters, true); }
            else if (sr.name.StartsWith("Límite")) { sr.transform.SetParent(physics, true); sr.enabled = false; }
            else if (sr.GetComponent<SupplyPickup>() || sr.GetComponent<Collider2D>()) { sr.sortingLayerName = "PropsBack"; sr.transform.SetParent(gameplay, true); }
            else { sr.sortingLayerName = "PropsBack"; sr.transform.SetParent(props, true); }
        }
        Object.FindFirstObjectByType<TilemapRenderer>().sortingLayerName = "Street";
        Object.FindFirstObjectByType<Canvas>().sortingLayerName = "UI";
    }

    private static void RepairHud(LastRailPrototype game)
    {
        var so = new SerializedObject(game);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        canvas.pixelPerfect = true;
        foreach (var image in canvas.GetComponentsInChildren<Image>(true))
        {
            if (image.GetComponent<Outline>() != null) { image.GetComponent<Outline>().enabled = false; image.color = new Color(0.025f, 0.055f, 0.06f, 0.94f); }
            image.raycastTarget = false;
        }
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true; text.fontSizeMin = 15; text.fontSizeMax = 18;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
        var state = (RectTransform)canvas.transform.Find("Estado");
        Layout(state, new Vector2(0, 1), new Vector2(16, -16), new Vector2(270, 118));
        var objective = (RectTransform)canvas.transform.Find("Objetivo");
        Layout(objective, new Vector2(1, 1), new Vector2(-16, -16), new Vector2(355, 86));
        var inventory = (RectTransform)canvas.transform.Find("Inventario");
        Layout(inventory, new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(210, 42));
        var action = (RectTransform)canvas.transform.Find("Acción");
        Layout(action, new Vector2(0.5f, 0), new Vector2(0, 106), new Vector2(420, 34));
        var dialogue = (RectTransform)canvas.transform.Find("Diálogo");
        Layout(dialogue, new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(800, 64));
        AttachText(so, "healthText", state, new Vector2(12, -29), new Vector2(246, 22));
        AttachText(so, "fuelText", state, new Vector2(12, -72), new Vector2(246, 22));
        AttachText(so, "objectiveText", objective, new Vector2(14, -28), new Vector2(327, 50));
        AttachText(so, "suppliesText", inventory, new Vector2(10, -8), new Vector2(190, 26));
        AttachText(so, "promptText", action, new Vector2(12, -4), new Vector2(396, 26));
        AttachText(so, "dialogueText", dialogue, new Vector2(16, -8), new Vector2(768, 48));
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.text.Contains("MARCO")) { text.transform.SetParent(state, false); Layout(text.rectTransform, new Vector2(0, 1), new Vector2(12, -8), new Vector2(246, 20)); text.fontSizeMax = 14; text.fontSizeMin = 14; }
            if (text.name == "OBJETIVO ACTUAL") { text.transform.SetParent(objective, false); Layout(text.rectTransform, new Vector2(0, 1), new Vector2(14, -8), new Vector2(327, 20)); text.fontSizeMax = 14; text.fontSizeMin = 14; }
        }
        for (int i = 0; i < 2; i++)
        {
            var fill = (Image)so.FindProperty(i == 0 ? "healthFill" : "fuelFill").objectReferenceValue;
            var bar = (RectTransform)fill.transform.parent; bar.SetParent(state, false);
            Layout(bar, new Vector2(0, 1), new Vector2(12, i == 0 ? -53 : -96), new Vector2(246, 9));
            fill.sprite = Resources.Load<Sprite>("LastRail/Generated/white_pixel");
        }
    }
    private static void AttachText(SerializedObject so, string field, RectTransform parent, Vector2 position, Vector2 size)
    {
        var text = (TMP_Text)so.FindProperty(field).objectReferenceValue;
        text.transform.SetParent(parent, false); Layout(text.rectTransform, new Vector2(0, 1), position, size);
    }
    private static void Layout(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; rect.localScale = Vector3.one;
    }
}
