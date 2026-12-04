using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class LastRailV45StationAuthoring
{
    private const string RootName = "V45 | Equipamiento e iluminación";
    private const string Art = "Assets/LastRailV3/Art/";
    private static readonly int[] Rooms = { 0, 3, 5 };

    // One authored profile per station; offsets are relative to the existing room's floor anchor.
    private static readonly (string[] furniture, Color light, string prompt, string note)[] Profiles =
    {
        (new[]{ "Mercado/farol", "Mercado/cajas", "Mercado/cartel_viejo" }, new Color(1f,.73f,.49f), "Leer aviso del refugio", "REFUGIO · Los auxilios son independientes del encargo de Elena. El Fénix espera en el andén oeste."),
        (new[]{ "Trigo/pacas", "Trigo/cerca", "Trigo/cartel" }, new Color(1f,.84f,.56f), "Leer tablilla de carga", "CARGA · Revisa los pisos altos y el apeadero antes de volver con el granjero."),
        (new[]{ "Hardware/Equipamiento/panel_herramientas", "Hardware/Equipamiento/tuberias", "Hardware/Equipamiento/cuadro_electrico" }, new Color(.71f,.86f,1f), "Inspeccionar panel de servicio", "SERVICIO · Los repuestos del encargo se entregan al contacto de la estación. Espera la pausa de los peligros intermitentes."),
        (new[]{ "Central/Equipamiento/lampara", "Central/Equipamiento/maletas", "Central/Equipamiento/panel_horarios" }, new Color(.83f,.89f,1f), "Consultar panel de andenes", "ANDENES · Reúne los recursos antes de elegir con quién seguir. El embarque está al este."),
        (new[]{ "Genesis/Equipamiento/mesa_laboratorio", "Genesis/Equipamiento/conducto_energia", "Genesis/Equipamiento/terminal" }, new Color(.53f,.91f,1f), "Consultar terminal de servicio", "SERVICIO · Recupera los componentes y preséntalos al ingeniero antes de operar la consola del núcleo.")
    };

    // Retained as an explicit migration tool; not exposed as an everyday Editor command.
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            for (int i = 0; i < Profiles.Length; i++) ApplyOne(i);
        }
        finally
        {
            if (previous.Any(s => s.isActive && s.isLoaded && !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    private static void ApplyOne(int index)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{LastRailCampaign.Scenes[index]}.unity");
        var profile = Profiles[index];
        var transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(false)).ToArray();
        var rooms = transforms.Where(t => t.name.StartsWith("Interior ·", StringComparison.Ordinal)).OrderBy(t => t.position.x).ToArray();
        if (rooms.Length != 7) throw new InvalidOperationException($"{scene.name}: número inesperado de interiores: {rooms.Length}");
        var art = profile.furniture.Select(LoadSprite).ToArray();
        var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == RootName) ?? new GameObject(RootName);
        var layers = SortingLayer.layers.Where(layer => layer.name == "Buildings" || layer.name == "PropsBack").Select(layer => layer.id).ToArray();
        if (layers.Length != 2) throw new InvalidOperationException("Faltan las capas Buildings o PropsBack.");
        RemasteredVisuals.EnsureAmbient(scene);
        RemasteredVisuals.SetPanoramaUnlit(scene);

        for (int slot = 0; slot < Rooms.Length; slot++)
        {
            var room = rooms[Rooms[slot]];
            var item = Child(root.transform, $"{slot + 1:00} · {art[slot].name}");
            var sprite = Get<SpriteRenderer>(item);
            sprite.sprite = art[slot];
            sprite.sortingLayerName = "Buildings";
            sprite.sortingOrder = 4;
            var roomArt = room.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.sortingLayerName == "Buildings");
            if (roomArt != null) sprite.sharedMaterial = roomArt.sharedMaterial;
            float scale = Mathf.Min(1.25f, 1.9f / Mathf.Max(sprite.sprite.bounds.size.x, sprite.sprite.bounds.size.y));
            item.transform.localScale = Vector3.one * scale;
            var position = room.position + new Vector3(slot == 1 ? .1f : -1.55f, .05f - scale * sprite.sprite.bounds.min.y, 0f);
            item.transform.position = position;

            var lightObject = Child(root.transform, $"Luz interior {slot + 1:00}");
            lightObject.transform.position = room.position + new Vector3(slot == 1 ? .4f : -1f, 2f, 0);
            var light = Get<Light2D>(lightObject);
            light.lightType = Light2D.LightType.Point;
            light.color = profile.light;
            light.intensity = slot == 1 ? .42f : .55f;
            light.pointLightInnerRadius = .55f;
            light.pointLightOuterRadius = slot == 1 ? 3.8f : 3.2f;
            SetLayers(light, layers);

            if (slot != 2) continue;
            var reader = new SerializedObject(Get<V3Mechanism>(item));
            reader.FindProperty("kind").enumValueIndex = (int)V3Mechanism.MechanismKind.Document;
            reader.FindProperty("contextualLabel").stringValue = profile.prompt;
            reader.FindProperty("interactionText").stringValue = profile.note;
            reader.ApplyModifiedPropertiesWithoutUndo();
        }

        // Power-gate an existing OPTIONAL branch, not the route to a mission item.
        if (index == 2)
        {
            var relay = transforms.FirstOrDefault(t => t.name == "Interruptor - abrir compuerta")?.GetComponent<V3Mechanism>();
            if (relay != null)
            {
                var control = new SerializedObject(relay);
                if (control.FindProperty("linked").objectReferenceValue is V3Mechanism gate)
                {
                    control.FindProperty("kind").enumValueIndex = (int)V3Mechanism.MechanismKind.Generator;
                    control.FindProperty("contextualLabel").stringValue = "Restablecer corriente auxiliar";
                    control.FindProperty("interactionText").stringValue = "Corriente auxiliar restablecida. La compuerta de servicio queda operativa.";
                    control.ApplyModifiedPropertiesWithoutUndo();
                    var door = new SerializedObject(gate);
                    door.FindProperty("kind").enumValueIndex = (int)V3Mechanism.MechanismKind.Door;
                    door.FindProperty("powerSource").objectReferenceValue = relay;
                    door.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"No se pudo guardar {scene.name}");
        Debug.Log($"NITRO {scene.name}: {Rooms.Length} interiores equipados, una lectura recurrente y luces 2D locales.");
    }

    private static Sprite LoadSprite(string file)
    {
        string path = Art + file + ".png";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault()
            ?? throw new InvalidOperationException($"Sprite no encontrado: {path}");
    }

    private static GameObject Child(Transform root, string name)
    {
        var item = root.Find(name);
        if (item != null) return item.gameObject;
        var g = new GameObject(name); g.transform.SetParent(root, false); return g;
    }

    private static T Get<T>(GameObject item) where T : Component => item.TryGetComponent<T>(out var component) ? component : item.AddComponent<T>();

    private static void SetLayers(Light2D light, int[] layers)
    {
        var config = new SerializedObject(light);
        var target = config.FindProperty("m_ApplyToSortingLayers");
        if (target == null) throw new InvalidOperationException("Light2D no expone sus capas esperadas.");
        target.arraySize = layers.Length;
        for (int i = 0; i < layers.Length; i++) target.GetArrayElementAtIndex(i).intValue = layers[i];
        config.ApplyModifiedPropertiesWithoutUndo();
    }
}
