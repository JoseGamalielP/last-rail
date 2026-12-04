using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// An index rather than a second hierarchy: the authored parent and serialized paths are authoritative.
public sealed class RemasteredSceneIndex : EditorWindow
{
    private Vector2 scroll;
    private string filter = "";
    private bool includeInactive;
    private readonly Dictionary<string, bool> expanded = new();
    private (string group, Transform actor)[] entries = Array.Empty<(string, Transform)>();
    private bool dirty = true;

    [MenuItem("LAST RAIL/Remastered/Índice de escena")]
    public static void ShowIndex() => GetWindow<RemasteredSceneIndex>("Last Rail · Escena");

    private void OnEnable() => EditorApplication.hierarchyChanged += Invalidate;
    private void OnDisable() => EditorApplication.hierarchyChanged -= Invalidate;
    private void Invalidate() { dirty = true; Repaint(); }

    private void OnGUI()
    {
        var scene = SceneManager.GetActiveScene();
        if (dirty)
        {
            entries = scene.IsValid() && scene.isLoaded ? scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(t => (Category(t), t)).Where(row => !string.IsNullOrEmpty(row.Item1)).ToArray()
                : Array.Empty<(string, Transform)>();
            dirty = false;
        }
        EditorGUILayout.LabelField(scene.name, EditorStyles.boldLabel);
        filter = EditorGUILayout.TextField("Buscar objeto", filter);
        includeInactive = EditorGUILayout.Toggle("Incluir inactivos", includeInactive);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var group in entries.Where(e => e.actor && (includeInactive || e.actor.gameObject.activeInHierarchy) &&
                     e.actor.name.IndexOf(filter ?? "", StringComparison.InvariantCultureIgnoreCase) >= 0)
                     .GroupBy(e => e.group).OrderBy(g => g.Key))
        {
            if (!expanded.TryGetValue(group.Key, out var open)) open = true;
            expanded[group.Key] = EditorGUILayout.Foldout(open, $"{group.Key} ({group.Count()})", true);
            if (!expanded[group.Key]) continue;
            foreach (var item in group)
            {
                if (!GUILayout.Button(item.actor.name, EditorStyles.miniButton)) continue;
                Selection.activeGameObject = item.actor.gameObject;
                EditorGUIUtility.PingObject(item.actor.gameObject);
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private static string Category(Transform t)
    {
        if (t.TryGetComponent<LastRailPrototype>(out _) || t.TryGetComponent<CampaignStation>(out _) || t.TryGetComponent<TrainJourney>(out _)) return "00 · Sistemas";
        if (t.TryGetComponent<Camera>(out _)) return "01 · Cámaras";
        if (t.TryGetComponent<V3Parallax>(out _)) return "02 · Fondos";
        if (t.TryGetComponent<Tilemap>(out _)) return "03 · Terreno";
        if (t.name.StartsWith("V3 |", StringComparison.Ordinal)) return "04 · Arquitectura modular";
        if (t.name.StartsWith("Interior ·", StringComparison.Ordinal)) return "05 · Interiores";
        if (t.TryGetComponent<V3Mechanism>(out _) || t.TryGetComponent<MarketInteractive>(out _) || t.TryGetComponent<SupplyPickup>(out _)) return "07 · Interacción";
        if (t.TryGetComponent<PlayerController>(out _) || t.TryGetComponent<NpcIdleAnimator>(out _)) return "08 · Personajes";
        if (t.TryGetComponent<EnemyController>(out _)) return "09 · Enemigos";
        if (t.TryGetComponent<Light2D>(out _)) return "10 · Iluminación";
        if (t.TryGetComponent<ParticleSystem>(out _)) return "11 · Efectos";
        return t.TryGetComponent<Canvas>(out _) ? "12 · Interfaz" : null;
    }
}
