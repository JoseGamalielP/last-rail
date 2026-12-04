using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Adds reversible, scene-authored optional caches to existing Market interiors.</summary>
public static class LastRailV4MarketSetup
{
    private const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    private const string ContentRootName = "V4 | Exploración del Mercado";
    private const string CrateSpritePath = "Assets/LastRailModular/01_Mercado/Obstaculos/mercado_b_053.png";
    private const string NoticeSpritePath = "Assets/Resources/LastRail/Modern/Environment/Props/hanging_sign.png";

    [MenuItem("LAST RAIL/V4/Preparar exploración del Mercado")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play Mode antes de modificar la escena.");
            return;
        }

        var originalSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var crateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrateSpritePath);
            if (crateSprite == null) throw new InvalidOperationException("No se pudo cargar el sprite modular de cajas: " + CrateSpritePath);
            var noticeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(NoticeSpritePath);
            if (noticeSprite == null) throw new InvalidOperationException("No se pudo cargar el cartel reutilizable: " + NoticeSpritePath);

            var anchors = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(transform => transform.gameObject.scene == scene && transform.name.StartsWith("Interior", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            ConfigureOptionalDoor(scene);
            var rootObject = scene.GetRootGameObjects().FirstOrDefault(root => root.name == ContentRootName);
            if (rootObject == null)
            {
                rootObject = new GameObject(ContentRootName);
                SceneManager.MoveGameObjectToScene(rootObject, scene);
            }

            AddCache(rootObject.transform, anchors, crateSprite, "Almacén con altillo", "Alijo de emergencia · almacén", new Vector3(0.9f, 0.05f, -0.2f));
            AddCache(rootObject.transform, anchors, crateSprite, "Cocina del refugio", "Alijo oculto · refugio", new Vector3(-3.0f, 0.05f, -0.2f));
            if (rootObject.transform.Find("Aviso del mercado") == null)
                AddNotice(rootObject.transform, anchors, noticeSprite);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"V4 Mercado: puerta opcional reversible, 2 alijos y 1 aviso interactivo instalados ({anchors.Length} interiores encontrados).");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
        finally
        {
            if (originalSetup != null && originalSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
        }
    }

    private static void ConfigureOptionalDoor(Scene scene)
    {
        var gate = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(transform => transform.gameObject.scene == scene && transform.name == "Compuerta de acceso opcional");
        var mechanism = gate != null ? gate.GetComponent<V3Mechanism>() : null;
        if (mechanism == null)
        {
            Debug.LogWarning("V4 Mercado: no se pudo localizar la compuerta opcional V3 para hacerla reversible.");
            return;
        }
        var serialized = new SerializedObject(mechanism);
        serialized.FindProperty("kind").enumValueIndex = 8; // Door, with the existing V3 switch still linked.
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("LAST RAIL/V4/Inspeccionar posiciones del Mercado")]
    public static void InspectLayout()
    {
        var originalSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!transform.gameObject.scene.IsValid()) continue;
                    if (transform.name.StartsWith("Interior", System.StringComparison.OrdinalIgnoreCase) || transform.name.Contains("Salida") || transform.name.Contains("Compuerta") || transform.name.Contains("Interruptor") || transform.GetComponent<V3Mechanism>() != null)
                    {
                        var mechanism = transform.GetComponent<V3Mechanism>();
                        string kind = mechanism == null ? "" : new SerializedObject(mechanism).FindProperty("kind").enumDisplayNames[new SerializedObject(mechanism).FindProperty("kind").enumValueIndex];
                        Debug.Log($"V4 MARKET POSITION | {transform.name} | {transform.position} | {kind}");
                    }
                }
        }
        finally
        {
            if (originalSetup != null && originalSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
        }
    }

    private static void AddCache(Transform parent, Transform[] anchors, Sprite sprite, string key, string objectName, Vector3 offset)
    {
        var anchor = anchors.FirstOrDefault(transform => transform.name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);
        if (anchor == null)
        {
            Debug.LogWarning("V4 Mercado: no se encontró interior para " + objectName + "; alijo omitido.");
            return;
        }

        var cache = parent.Find(objectName)?.gameObject;
        bool created = cache == null;
        if (created) cache = new GameObject(objectName);
        cache.transform.SetParent(parent, false);
        cache.transform.position = anchor.position + offset;
        cache.transform.localScale = Vector3.one * 0.85f;
        var renderer = cache.GetComponent<SpriteRenderer>() ?? cache.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 12;
        renderer.sharedMaterial = anchor.GetComponentInChildren<SpriteRenderer>(true)?.sharedMaterial;

        var mechanism = cache.GetComponent<V3Mechanism>() ?? cache.AddComponent<V3Mechanism>();
        var serialized = new SerializedObject(mechanism);
        serialized.FindProperty("kind").enumValueIndex = 2; // SupplyCrate; existing interaction and health recovery.
        serialized.FindProperty("visual").objectReferenceValue = renderer;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        if (created) Undo.RegisterCreatedObjectUndo(cache, "Add V4 optional market cache");
    }

    private static void AddNotice(Transform parent, Transform[] anchors, Sprite sprite)
    {
        var anchor = anchors.FirstOrDefault(transform => transform.name.IndexOf("Lonja de alimentos", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (anchor == null)
        {
            Debug.LogWarning("V4 Mercado: no se encontró la lonja para el aviso de navegación.");
            return;
        }
        var notice = new GameObject("Aviso del mercado");
        notice.transform.SetParent(parent, false);
        notice.transform.position = anchor.position + new Vector3(0.8f, 1.25f, -0.2f);
        notice.transform.localScale = Vector3.one * 0.7f;
        var renderer = notice.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 12;
        var mechanism = notice.AddComponent<V3Mechanism>();
        var serialized = new SerializedObject(mechanism);
        serialized.FindProperty("kind").enumValueIndex = 10; // Document.
        serialized.FindProperty("visual").objectReferenceValue = renderer;
        serialized.FindProperty("interactionText").stringValue = "AVISO DEL MERCADO\nEl andén de salida está al este. Recupera los suministros y vuelve con Elena antes de embarcar.";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Undo.RegisterCreatedObjectUndo(notice, "Add V4 market notice");
    }
}
