using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class TrainInteriorAuthoring
{
    private const string Output = "Assets/LastRailV6/Train/Resources/" + TrainInterior.ResourcePath + ".prefab";
    private const string Modules = "Assets/LastRailV6/ProductionKit/Sprites/Train/phoenix_modules/train_";
    private const string Modern = "Assets/Resources/LastRail/Modern/";
    private const string Unlit = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const string Sky = "Assets/Art/ExpansionPack/Punto15_Final_Candidatos/Cielo_atardecer.png";
    private const int Version = 1;

    [MenuItem("LAST RAIL/V6/Generar interior del Tren Fénix")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de generar el interior.");

        var existing = AssetDatabase.LoadMainAssetAtPath(Output);
        if (existing)
        {
            if (!(existing is GameObject go) || !go.TryGetComponent<TrainInterior>(out var model))
                throw new InvalidOperationException($"La ruta está ocupada por un asset ajeno: {Output}");
            if (model.LayoutVersion == Version && model.IsConfigured())
            {
                Debug.Log($"Tren Fénix: el interior ya está al día: {Output}");
                return;
            }
        }

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Tren Fénix · Interior");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = root.AddComponent<TrainInterior>();
            Populate(model, Load<Material>(Unlit));
            if (!model.IsConfigured()) throw new InvalidOperationException("El recorrido interior no pasó la validación de autoría.");

            EnsureFolder("Assets/LastRailV6/Train/Resources");
            EnsureFolder("Assets/LastRailV6/Train/Resources/LastRailV6");
            PrefabUtility.SaveAsPrefabAsset(root, Output, out bool success);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(Output);
            if (!success || !saved || !saved.TryGetComponent<TrainInterior>(out var savedModel) || !savedModel.IsConfigured())
                throw new InvalidOperationException($"No se pudo verificar el prefab creado: {Output}");
            Debug.Log($"Tren Fénix: interior generado en {Output}");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void Populate(TrainInterior model, Material material)
    {
        var root = model.transform;
        float floor = TrainInterior.Floor;
        var hall = Group(root, "01 · Caja y pasillo");
        var furnishing = Group(root, "02 · Equipamiento");

        Draw(hall, "Atardecer original", Load<Sprite>(Sky), 0, -7.5f, 67f, 15f, -30, Color.white, material);
        var wall = Kit("wall");
        var window = Kit("window");
        var deck = Kit("floor");
        var bulkhead = Kit("bulkhead");
        var open = Kit("door_open");
        var closed = Kit("door_closed");
        var coupler = Kit("coupler");
        var bays = new[] { "Pasajeros", "Despensa", "Enfermería", "Servicio", "Cabina" };
        var colors = new[] { new Color(.94f,.81f,.70f), new Color(.92f,.93f,.79f),
            new Color(.83f,1f,.98f), new Color(.85f,.83f,.75f), new Color(.76f,.94f,1f) };
        for (int i = 0; i < bays.Length; i++)
        {
            float center = (i - 2) * 6f;
            var bay = Group(hall, bays[i]);
            for (int t = -2; t <= 2; t++)
            {
                float x = center + t * 1.2f;
                Draw(bay, $"Panel {t + 3}", t == -1 || t == 1 ? window : wall,
                    x, floor - .12f, 1.205f, 3.82f, -20, colors[i], material);
                Draw(bay, $"Piso {t + 3}", deck, x, floor - .43f, 1.205f, 2.75f, 1, colors[i], material);
            }
            Draw(bay, "Dintel de techo", wall, center, 2.15f, 6.01f, .32f, 2, new Color(.66f,.7f,.67f), material);
            Draw(bay, "Bastidor inferior", wall, center, floor - .85f, 6.01f, .48f, -4, new Color(.6f,.62f,.64f), material);
            if (i == 0) continue;
            float joint = center - 3f;
            Draw(hall, $"Mamparo {i}", bulkhead, joint, floor, .76f, 3.77f, -11, colors[i], material);
            Draw(hall, $"Paso abierto {i}", open, joint, floor, 1.02f, 3.1f, -10, Color.white, material);
            Draw(hall, $"Acople {i}", coupler, joint, floor - .61f, 1.16f, 2.55f, 3, Color.white, material);
        }

        Draw(hall, "Testero de cola", closed, -14.52f, floor, 1f, 3.5f, -10, colors[0], material);
        Draw(hall, "Testero de cabeza", closed, 14.52f, floor, 1f, 3.5f, -10, colors[4], material);

        Fitting("Banca de descanso", "seat", -13.25f, 1.25f, 2.45f);
        Fitting("Radio de emergencia", "control", -10.85f, 1.49f, 2.55f);
        Fitting("Armario de provisiones", "storage", -6f, 1.4f, 2.63f);
        Fitting("Armario de botiquines", "medical", 0f, 1.4f, 2.68f);
        Fitting("Banco del taller", "workbench", 4.48f, 1.77f, 2.76f);
        Fitting("Estiba de combustible", "storage", 7.57f, 1.35f, 2.6f);
        Fitting("Mandos de conducción", "control", 12.45f, 1.9f, 2.9f);
        Prop("Provisiones originales", "food_supplies", -5.48f, .15f, .66f);
        Prop("Botiquín original", "medical_kit", .65f, .15f, .62f);
        Prop("Piezas originales", "mechanical_parts", 4.98f, .34f, .70f);
        Prop("Bidón original", "fuel_can", 7.93f, .02f, .87f);

        var idle = Slice(Modern + "Characters/Marco/idle.png", "idle_0");
        var actor = Draw(root, "Marco · actor de a bordo", idle, -13.73f, floor, 0f, 1.58f, 12, Color.white, material);

        var config = new SerializedObject(model);
        config.FindProperty("layoutVersion").intValue = Version;
        config.FindProperty("actor").objectReferenceValue = actor;
        config.FindProperty("idle").objectReferenceValue = idle;
        var steps = config.FindProperty("steps");
        steps.arraySize = 2;
        // The first slices are small disconnected details, not the character.
        steps.GetArrayElementAtIndex(0).objectReferenceValue = Slice(Modern + "Characters/Marco/walk_a.png", "walk_a_3");
        steps.GetArrayElementAtIndex(1).objectReferenceValue = Slice(Modern + "Characters/Marco/walk_b.png", "walk_b_1");

        var stops = config.FindProperty("stops");
        stops.arraySize = (int)TrainInterior.Action.Depart + 1;
        Stop(TrainInterior.Action.Rest, "Descanso", -13.25f);
        Stop(TrainInterior.Action.Aid, "Radio", -10.85f);
        Stop(TrainInterior.Action.Eat, "Despensa", -6f);
        Stop(TrainInterior.Action.Heal, "Enfermería", 0f);
        Stop(TrainInterior.Action.Repair, "Taller", 4.48f);
        Stop(TrainInterior.Action.Fuel, "Combustible", 7.57f);
        Stop(TrainInterior.Action.Depart, "Cabina", 12.45f);
        config.ApplyModifiedPropertiesWithoutUndo();

        void Fitting(string name, string key, float x, float w, float h) =>
            Draw(furnishing, name, Kit(key), x, floor, w, h, -2, Color.white, material);

        void Prop(string name, string key, float x, float heightAboveFloor, float size) =>
            Draw(furnishing, name, Slice(Modern + "Props/" + key + ".png", key + "_0"),
                x, floor + heightAboveFloor, 0f, size, 4, Color.white, material);

        void Stop(TrainInterior.Action action, string label, float x)
        {
            var sign = Group(root, "Puesto · " + label);
            sign.localPosition = new Vector3(x, 1.52f, 0f);
            var stop = stops.GetArrayElementAtIndex((int)action);
            stop.FindPropertyRelative("kind").enumValueIndex = (int)action;
            stop.FindPropertyRelative("label").stringValue = label;
            stop.FindPropertyRelative("sign").objectReferenceValue = sign;
        }
    }

    private static Sprite Kit(string key) => Load<Sprite>(Modules + key + ".png");

    private static Sprite Slice(string path, string name)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite && sprite.name == name) return sprite;
        throw new InvalidOperationException($"Falta el recorte {name}: {path}");
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new InvalidOperationException($"Falta {typeof(T).Name}: {path}");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        if (!AssetDatabase.IsValidFolder(path)) throw new InvalidOperationException($"No se pudo crear {path}.");
    }

    private static Transform Group(Transform parent, string name)
    {
        var child = new GameObject(name);
        SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
        child.transform.SetParent(parent, false);
        return child.transform;
    }

    // x is the sprite's horizontal center; y is the bottom of its rect, independent of import pivot.
    private static SpriteRenderer Draw(Transform parent, string name, Sprite sprite, float x, float y,
        float width, float height, int order, Color tint, Material material)
    {
        var t = Group(parent, name);
        Bounds bounds = sprite.bounds;
        float sy = height / bounds.size.y;
        float sx = width > 0f ? width / bounds.size.x : sy;
        t.localScale = new Vector3(sx, sy, 1);
        t.localPosition = new Vector3(x - bounds.center.x * sx, y - bounds.min.y * sy, 0f);
        var renderer = t.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.color = tint;
        renderer.sortingOrder = order;
        return renderer;
    }
}
