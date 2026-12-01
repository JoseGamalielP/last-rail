using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class LastRailPrototypeBuilder
{
    // Mantiene la escena editable y sincronizada con los sprites del prototipo.
    private const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    private const string GeneratedFolder = "Assets/Resources/LastRail/Generated";

    [MenuItem("LAST RAIL/Reconstruir prototipo del nivel 1")]
    public static void RebuildPrototypeScene()
    {
        if (!EditorUtility.DisplayDialog("Reconstrucción antigua", "Esta herramienta sustituye el mercado por el prototipo antiguo. Se conservará un respaldo. ¿Continuar?", "Reconstruir", "Cancelar")) return;
        MarketSceneSafety.OpenPreservingChanges();
        PrepareAssets();
        BuildScene();
    }

    [MenuItem("LAST RAIL/Generar vista previa del nivel 1")]
    public static void CaptureLayoutPreview()
    {
        MarketSceneSafety.OpenPreservingChanges();

        Camera camera = Camera.main ?? Object.FindFirstObjectByType<Camera>();
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (camera == null || canvas == null)
        {
            Debug.LogError("LAST RAIL: no se pudo generar la vista previa.");
            return;
        }

        RenderTexture previewTarget = new(1280, 720, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousActive = RenderTexture.active;
        RenderTexture previousTarget = camera.targetTexture;
        RenderMode previousMode = canvas.renderMode;
        Camera previousCanvasCamera = canvas.worldCamera;
        float previousPlaneDistance = canvas.planeDistance;

        camera.targetTexture = previewTarget;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        Canvas.ForceUpdateCanvases();
        camera.Render();

        RenderTexture.active = previewTarget;
        Texture2D image = new(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        image.Apply();
        string outputPath = Path.GetFullPath("Library/LastRailLayoutPreview.png");
        File.WriteAllBytes(outputPath, image.EncodeToPNG());

        canvas.renderMode = previousMode;
        canvas.worldCamera = previousCanvasCamera;
        canvas.planeDistance = previousPlaneDistance;
        camera.targetTexture = previousTarget;
        RenderTexture.active = previousActive;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(previewTarget);
        Debug.Log("LAST RAIL PREVIEW: " + outputPath);
    }

    private static void PrepareAssets()
    {
        EnsureWhitePixelAsset();
        EnsureTmpFontAsset();
        ConfigureSourceTexture("Assets/Resources/LastRail/marco_powerpoint_sheet.png", 512);
        ConfigureSourceTexture("Assets/Resources/LastRail/elena_sheet.png", 2048);
        ConfigureSourceTexture("Assets/Resources/LastRail/infectado_sheet.png", 2048);
        GenerateCharacterFrames();
        ConfigureSprite("Assets/Resources/LastRail/estacion_mercado.png", 100f, new Vector2(0.5f, 0.5f), false);
        ConfigureSprite(GeneratedFolder + "/marco_idle.png", 100f, new Vector2(0.5f, 0.08f), true);
        ConfigureSprite(GeneratedFolder + "/marco_walk_a.png", 100f, new Vector2(0.5f, 0.08f), true);
        ConfigureSprite(GeneratedFolder + "/marco_walk_b.png", 100f, new Vector2(0.5f, 0.08f), true);
        ConfigureSprite(GeneratedFolder + "/elena_idle.png", 150f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite(GeneratedFolder + "/elena_step_a.png", 150f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite(GeneratedFolder + "/elena_step_b.png", 150f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite(GeneratedFolder + "/infectado_idle.png", 150f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite(GeneratedFolder + "/infectado_walk.png", 150f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite(GeneratedFolder + "/white_pixel.png", 16f, new Vector2(0.5f, 0.5f), true);
        string[] itemNames = { "ammo", "scrap", "food", "medkit", "fuel" };
        foreach (string itemName in itemNames)
            ConfigureSprite($"Assets/Resources/LastRail/Items/{itemName}.png", 512f, new Vector2(0.5f, 0.08f), true);
        ConfigureSprite("Assets/Resources/LastRail/Obstacles/barricade.png", 512f, new Vector2(0.5f, 0.04f), true);
        ConfigureSprite("Assets/Resources/LastRail/Obstacles/debris.png", 512f, new Vector2(0.5f, 0.04f), true);
        ConfigureSprite("Assets/Resources/LastRail/Effects/pickup_marker.png", 512f, new Vector2(0.5f, 0.02f), true);

        string modernRoot = "Assets/Resources/LastRail/Modern";
        foreach (string frame in new[] { "idle", "walk_a", "walk_b" })
            ConfigureSprite($"{modernRoot}/Characters/Marco/{frame}.png", 100f, new Vector2(0.5f, 0.02f), true);
        EnsureMarcoAnimator(modernRoot);
        foreach (string frame in new[] { "idle", "step_a", "step_b" })
            ConfigureSprite($"{modernRoot}/Characters/Elena/{frame}.png", 150f, new Vector2(0.5f, 0.02f), true);
        foreach (string frame in new[] { "idle", "walk" })
            ConfigureSprite($"{modernRoot}/Enemies/Infected/{frame}.png", 150f, new Vector2(0.5f, 0.02f), true);
        foreach (string prop in new[] { "road_barricade", "rubble", "spore_zone", "locked_gate", "medical_kit", "fuel_can", "food_supplies", "mechanical_parts" })
            ConfigureSprite($"{modernRoot}/Props/{prop}.png", 128f, new Vector2(0.5f, 0.02f), true);
        foreach (string facade in new[]
        {
            "apartment_brick", "shop_blue", "pharmacy", "mechanic_shop", "boarded_store", "narrow_residence",
            "glass_office", "market_stall", "fire_escape_facade", "rooftop_utility", "pipe_wall", "collapsed_corner"
        })
            ConfigureSprite($"{modernRoot}/Environment/Facades/{facade}.png", 100f, new Vector2(0.5f, 0.02f), true);
        foreach (string prop in new[]
        {
            "streetlamp", "utility_pole", "hydrant", "dumpster", "trash_pile", "bus_stop", "vending_machine",
            "newspaper_kiosk", "hanging_sign", "wall_ac", "fire_escape", "drainpipes", "antenna", "water_tank",
            "construction_fence", "overgrown_planter"
        })
            ConfigureSprite($"{modernRoot}/Environment/Props/{prop}.png", 100f, new Vector2(0.5f, 0.02f), true);
        ConfigureSprite($"{modernRoot}/Environment/Backgrounds/market_far_background_v2.png", 100f, new Vector2(0.5f, 0.5f), true);
        foreach (string tile in new[]
        {
            "sidewalk_clean", "sidewalk_cracked", "asphalt_clean", "asphalt_cracked", "asphalt_marked",
            "curb_corner", "curb_straight", "drain", "brick_clean", "brick_damaged", "brick_vines",
            "plaster_clean", "plaster_damaged", "window", "window_broken", "window_boarded", "shutter",
            "awning", "awning_torn", "storefront", "door_dark", "door_glass", "crate", "shop_clutter",
            "roof_metal", "roof_vent", "brick_rubble", "wall_rubble"
        })
            ConfigureSprite($"{modernRoot}/Tiles/Market/{tile}.png", 64f, new Vector2(0.5f, 0.5f), true);
        EnsureMarketTileAssets(modernRoot);
    }

    private static void EnsureMarcoAnimator(string modernRoot)
    {
        string folder = modernRoot + "/Animations";
        string controllerPath = folder + "/Marco.controller";
        Directory.CreateDirectory(folder);
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            return;

        Sprite idle = AssetDatabase.LoadAssetAtPath<Sprite>(modernRoot + "/Characters/Marco/idle.png");
        Sprite walkA = AssetDatabase.LoadAssetAtPath<Sprite>(modernRoot + "/Characters/Marco/walk_a.png");
        Sprite walkB = AssetDatabase.LoadAssetAtPath<Sprite>(modernRoot + "/Characters/Marco/walk_b.png");
        if (idle == null || walkA == null || walkB == null)
            return;

        AnimationClip idleClip = CreateSpriteClip("Marco_Idle", new[] { idle }, 4f);
        AnimationClip walkClip = CreateSpriteClip("Marco_Walk", new[] { walkA, walkB, walkA, walkB }, 8f);
        AssetDatabase.CreateAsset(idleClip, folder + "/Marco_Idle.anim");
        AssetDatabase.CreateAsset(walkClip, folder + "/Marco_Walk.anim");

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorState idleState = controller.layers[0].stateMachine.AddState("Idle");
        idleState.motion = idleClip;
        AnimatorState walkState = controller.layers[0].stateMachine.AddState("Walk");
        walkState.motion = walkClip;
        controller.layers[0].stateMachine.defaultState = idleState;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.05f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");
        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.05f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");
        AssetDatabase.SaveAssets();
    }

    private static AnimationClip CreateSpriteClip(string name, Sprite[] sprites, float frameRate)
    {
        AnimationClip clip = new() { name = name, frameRate = frameRate };
        EditorCurveBinding binding = new()
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / frameRate, value = sprites[i] };
        keys[^1] = new ObjectReferenceKeyframe { time = sprites.Length / frameRate, value = sprites[0] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    private static void EnsureMarketTileAssets(string modernRoot)
    {
        string folder = modernRoot + "/Tiles/Market/TileAssets";
        Directory.CreateDirectory(folder);
        foreach (string tileName in new[]
        {
            "sidewalk_clean", "sidewalk_cracked", "asphalt_clean", "asphalt_cracked", "asphalt_marked",
            "brick_clean", "brick_damaged", "brick_vines", "plaster_clean", "plaster_damaged", "window",
            "window_broken", "window_boarded", "shutter", "awning", "awning_torn", "storefront",
            "door_dark", "door_glass", "crate", "shop_clutter", "roof_metal", "roof_vent",
            "brick_rubble", "wall_rubble"
        })
        {
            string assetPath = folder + "/" + tileName + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{modernRoot}/Tiles/Market/{tileName}.png");
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = tileName;
                tile.colliderType = Tile.ColliderType.None;
                tile.sprite = sprite;
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            else if (tile.sprite != sprite)
            {
                tile.sprite = sprite;
                EditorUtility.SetDirty(tile);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static void EnsureTmpFontAsset()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            TMP_PackageUtilities.ImportProjectResourcesMenu();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }

    private static void EnsureWhitePixelAsset()
    {
        Directory.CreateDirectory(GeneratedFolder);
        string path = GeneratedFolder + "/white_pixel.png";
        if (File.Exists(path))
            return;

        Texture2D texture = new(16, 16, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static bool SceneNeedsUpgrade()
    {
        if (!File.Exists(ScenePath))
            return true;
        string sceneText = File.ReadAllText(ScenePath);
        return !sceneText.Contains("m_Name: Marco") ||
               !sceneText.Contains("m_Name: Provisiones") ||
               !sceneText.Contains("m_Name: Infectado") ||
               !sceneText.Contains("m_Name: Escenario Tilemap") ||
               !sceneText.Contains("m_Name: Fachadas por secciones") ||
               !sceneText.Contains("TextMeshProUGUI");
    }

    private static void BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject cameraObject = new("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.04f, 0.06f);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        GameObject bootstrap = new("LAST RAIL - Nivel 1");
        LastRailPrototype prototype = bootstrap.AddComponent<LastRailPrototype>();
        prototype.BuildForEditor();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("LAST RAIL: escena visible en modo edición y sprites del usuario integrados.");
    }

    private static void GenerateCharacterFrames()
    {
        Directory.CreateDirectory(GeneratedFolder);
        const string versionMarker = "Library/LastRailSpriteFrames-v6.marker";
        bool force = !File.Exists(versionMarker);
        bool created = false;
        created |= WriteFrame("Assets/Resources/LastRail/marco_powerpoint_sheet.png", new RectInt(384, 192, 128, 192), GeneratedFolder + "/marco_idle.png", false, force);
        created |= WriteFrame("Assets/Resources/LastRail/marco_powerpoint_sheet.png", new RectInt(128, 0, 128, 192), GeneratedFolder + "/marco_walk_a.png", false, force);
        created |= WriteFrame("Assets/Resources/LastRail/marco_powerpoint_sheet.png", new RectInt(256, 0, 128, 192), GeneratedFolder + "/marco_walk_b.png", false, force);
        created |= WriteFrame("Assets/Resources/LastRail/elena_sheet.png", new RectInt(90, 380, 160, 275), GeneratedFolder + "/elena_idle.png", true, force);
        created |= WriteFrame("Assets/Resources/LastRail/elena_sheet.png", new RectInt(380, 380, 160, 275), GeneratedFolder + "/elena_step_a.png", true, force);
        created |= WriteFrame("Assets/Resources/LastRail/elena_sheet.png", new RectInt(670, 380, 160, 275), GeneratedFolder + "/elena_step_b.png", true, force);
        created |= WriteFrame("Assets/Resources/LastRail/infectado_sheet.png", new RectInt(90, 380, 160, 275), GeneratedFolder + "/infectado_idle.png", true, force);
        created |= WriteFrame("Assets/Resources/LastRail/infectado_sheet.png", new RectInt(940, 380, 190, 275), GeneratedFolder + "/infectado_walk.png", true, force);
        if (force)
            File.WriteAllText(versionMarker, "6");
        if (created)
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static bool WriteFrame(string sourcePath, RectInt region, string outputPath, bool removeBackground, bool force)
    {
        if (!force && File.Exists(outputPath))
            return false;
        Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
        if (source == null || !source.isReadable)
            return false;
        Color[] pixels = source.GetPixels(region.x, region.y, region.width, region.height);
        if (removeBackground)
        {
            Color background = source.GetPixel(8, 8);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color pixel = pixels[i];
                float difference = Mathf.Abs(pixel.r - background.r) + Mathf.Abs(pixel.g - background.g) + Mathf.Abs(pixel.b - background.b);
                if (difference < 0.075f)
                    pixels[i] = new Color(pixel.r, pixel.g, pixel.b, 0f);
            }
        }
        Texture2D frame = new(region.width, region.height, TextureFormat.RGBA32, false);
        frame.filterMode = FilterMode.Point;
        frame.SetPixels(pixels);
        frame.Apply();
        File.WriteAllBytes(outputPath, frame.EncodeToPNG());
        Object.DestroyImmediate(frame);
        return true;
    }

    private static void ConfigureSourceTexture(string path, int maxSize)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;
        bool changed = importer.textureType != TextureImporterType.Default || !importer.isReadable || importer.filterMode != FilterMode.Point || importer.maxTextureSize != maxSize;
        if (!changed)
            return;
        importer.textureType = TextureImporterType.Default;
        importer.isReadable = true;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxSize;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void ConfigureSprite(string path, float pixelsPerUnit, Vector2 pivot, bool pointFilter)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return;
        TextureImporterSettings settings = new();
        importer.ReadTextureSettings(settings);
        bool changed = importer.textureType != TextureImporterType.Sprite ||
                       importer.spriteImportMode != SpriteImportMode.Single ||
                       Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f ||
                       settings.spritePivot != pivot || settings.spriteAlignment != (int)SpriteAlignment.Custom;
        if (!changed)
            return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.isReadable = false;
        importer.filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}
