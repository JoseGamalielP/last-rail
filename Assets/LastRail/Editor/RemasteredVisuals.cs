using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class RemasteredVisuals
{
    private const string AmbientName = "10_Lighting | Ambient coverage";
    private const string OldAmbient = "Base neutra de arquitectura";
    private const string NitroRoot = "V45 | Equipamiento e iluminación";
    private const string RendererPath = "Assets/Settings/Renderer2D.asset";
    private static readonly string[] PanoramaLayers = { "BackgroundFar", "BackgroundMid" };

    public static GameObject Nitro(Scene scene) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == NitroRoot);

    public static void RestoreNitroScopeForControl(Scene scene)
    {
        var original = Nitro(scene)?.transform.Find(OldAmbient)?.GetComponent<Light2D>();
        if (!original) throw new InvalidOperationException("No hay luz global Nitro para el control.");
        SetLayers(original, SortingLayer.layers.Where(s => s.name == "Buildings" || s.name == "PropsBack").Select(s => s.id).ToArray());
    }

    // Keep the existing palette and light blends; only fill ambient gaps on the primary blend style.
    public static void EnsureAmbient(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        var nitro = Nitro(scene);
        if (nitro && nitro.transform.Find(OldAmbient) is Transform retired && retired)
            retired.gameObject.SetActive(false);
        var ambient = roots.FirstOrDefault(g => g.name == AmbientName);
        var coverage = new HashSet<int>();
        foreach (var light in roots.SelectMany(g => g.GetComponentsInChildren<Light2D>(false)))
        {
            if (!light.isActiveAndEnabled || light.lightType != Light2D.LightType.Global || light.blendStyleIndex != 0 || light.gameObject == ambient) continue;
            foreach (var id in ReadLayers(light))
                if (!coverage.Add(id)) throw new InvalidOperationException($"{scene.name}: luces globales solapadas para la capa {id}.");
        }
        var uncovered = SortingLayer.layers.Where(s => !coverage.Contains(s.id)).Select(s => s.id).ToArray();
        if (uncovered.Length == 0) { if (ambient) ambient.SetActive(false); return; }
        if (!ambient) { ambient = new GameObject(AmbientName); SceneManager.MoveGameObjectToScene(ambient, scene); }
        ambient.SetActive(true);
        if (!ambient.TryGetComponent<Light2D>(out var fallback)) fallback = ambient.AddComponent<Light2D>();
        fallback.lightType = Light2D.LightType.Global;
        fallback.blendStyleIndex = 0;
        fallback.color = Color.white;
        fallback.intensity = .96f;
        SetLayers(fallback, uncovered);
    }

    public static void SetPanoramaUnlit(Scene scene)
    {
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
        var renderer = new SerializedObject(data);
        // Some Renderer2D resources are legacy YAML fields, not SerializedProperties in URP 17.
        var lit = renderer.FindProperty("m_DefaultLitMaterial")?.objectReferenceValue as Material
            ?? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        var unlit = renderer.FindProperty("m_DefaultUnlitMaterial")?.objectReferenceValue as Material
            ?? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
        if (!lit || !unlit || (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null && !unlit.shader.isSupported))
            throw new InvalidOperationException("No hay material Sprite-Unlit compatible en Renderer2D.");

        // Use only actual panorama sprites on background layers; leave tiles, actors and material overrides untouched.
        foreach (var parallax in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<V3Parallax>(true)))
        {
            var sprite = parallax.GetComponent<SpriteRenderer>();
            if (!sprite || !sprite.sprite || !PanoramaLayers.Contains(sprite.sortingLayerName)) continue;
            if (sprite.sharedMaterial == lit) sprite.sharedMaterial = unlit;
        }
    }

    [MenuItem("LAST RAIL/Remastered/Aplicar recuperación de Mercado")]
    public static void ApplyMarket()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/EstacionDelMercado.unity");
        EnsureAmbient(scene);
        SetPanoramaUnlit(scene);
        OrganizeRootPresentation(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar Mercado.");
    }

    private static void OrganizeRootPresentation(Scene scene)
    {
        // Root-only reparenting into identity containers; preserve name, sibling order within each group and world position.
        // Terrain and the modular tree are deliberately left alone: tooling uses their root names and room-relative paths.
        Group("01_Cameras", g => g.TryGetComponent<Camera>(out _));
        Group("12_UI", g => g.TryGetComponent<Canvas>(out var canvas) && canvas.renderMode == RenderMode.ScreenSpaceOverlay);

        void Group(string name, Func<GameObject, bool> accepts)
        {
            var roots = scene.GetRootGameObjects();
            var candidates = roots.Where(accepts).ToArray();
            if (candidates.Length == 0) return;
            var group = roots.FirstOrDefault(g => g.name == name);
            if (!group)
            {
                group = new GameObject(name);
                SceneManager.MoveGameObjectToScene(group, scene);
                group.transform.SetSiblingIndex(candidates[0].transform.GetSiblingIndex());
            }
            foreach (var g in candidates) g.transform.SetParent(group.transform, true);
        }
    }

    private static int[] ReadLayers(Light2D light)
    {
        var array = new SerializedObject(light).FindProperty("m_ApplyToSortingLayers");
        return Enumerable.Range(0,array.arraySize).Select(i => array.GetArrayElementAtIndex(i).intValue).ToArray();
    }

    private static void SetLayers(Light2D light, int[] layers)
    {
        var config = new SerializedObject(light);
        var target = config.FindProperty("m_ApplyToSortingLayers");
        target.arraySize = layers.Length;
        for (int i=0; i<layers.Length; i++) target.GetArrayElementAtIndex(i).intValue = layers[i];
        config.ApplyModifiedPropertiesWithoutUndo();
    }
}
