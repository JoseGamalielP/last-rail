using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MarketRepairFinish
{
    static MarketRepairFinish() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists("Tools/market-roof.request"))
        {
            File.Delete("Tools/market-roof.request");
            var scene = MarketSceneSafety.OpenPreservingChanges();
            MarketSceneRepair.AlignRoof(GameObject.Find("Detalle - water_tank").GetComponent<SpriteRenderer>(), GameObject.Find("Fachada - market_stall").GetComponent<SpriteRenderer>());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Finish();
        }
        if (!File.Exists("Tools/market-finish.request")) return;
        File.Delete("Tools/market-finish.request");
        try { Finish(); }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Validation/FinishFailure.txt", e.ToString()); }
    }
    [MenuItem("LAST RAIL/Reparación/Verificar edición y capturar")]
    public static void Finish()
    {
        var scene = MarketSceneSafety.OpenPreservingChanges();
        // Verification is read-only: never reapply the one-off repair or prefab overrides here.
        var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
        var report = new System.Collections.Generic.List<string> { "EDIT MODE " + DateTime.Now.ToString("O") };
        void Check(bool ok, string message) { report.Add((ok ? "PASS " : "FAIL ") + message); }
        Check(!Application.isPlaying, "Escena inspeccionada fuera de Play");
        Check(components.All(c => c != null), "Sin scripts faltantes");
        Check(components.OfType<Camera>().Count() == 1, "Una cámara");
        Check(components.OfType<Canvas>().Count() == 1, "Un Canvas");
        Check(components.OfType<UnityEngine.EventSystems.EventSystem>().Count() <= 1, "Sin EventSystem duplicado (HUD sin botones)");
        Check(!components.OfType<UnityEngine.UI.Text>().Any(), "Todos los textos usan TMP");
        Check(components.OfType<SpriteRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).All(r => r.sprite != null), "Sprites de escena asignados en edición");
        var map = components.OfType<Tilemap>().Single();
        Check(map.GetUsedTilesCount() == 5 && map.cellBounds.size.x == 26, "Tilemap existente: 26 columnas, cinco tiles reutilizados");
        Check(map.GetComponent<TilemapCollider2D>() != null && map.GetComponent<CompositeCollider2D>() != null, "Colisión del Tilemap editable");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Level1/Tilemaps/Mercado.prefab").GetComponentInChildren<Tilemap>().GetUsedTilesCount() == 25, "Tile Palette: 25 tiles existentes");
        Check(components.OfType<SpriteRenderer>().Count(r => r.name.StartsWith("Fachada -")) == 7, "Siete fachadas conservadas");
        Check(components.OfType<SupplyPickup>().Count() == 3, "Tres suministros editables");
        Check(components.OfType<Renderer>().All(r => r.gameObject.hideFlags == HideFlags.None), "Renderers visibles para edición");
        File.WriteAllLines("Validation/EditMode.txt", report);
        var build = UnityEditor.Build.Reporting.BuildReport.GetLatestReport();
        if (build != null)
        {
            var warnings = build.steps.SelectMany(step => step.messages).Where(m => m.type == LogType.Warning)
                .GroupBy(m => m.content).Select(group => group.Count() + " x " + group.Key);
            File.WriteAllLines("Validation/BuildWarnings.txt", warnings);
        }
        LastRailPrototypeBuilder.CaptureLayoutPreview();
        File.Copy("Library/LastRailLayoutPreview.png", "Validation/EstacionDelMercado-Edit.png", true);
        var camera = Camera.main;
        Vector3 originalPosition = camera.transform.position;
        try
        {
            camera.transform.position = new Vector3(3.2f, originalPosition.y, originalPosition.z);
            LastRailPrototypeBuilder.CaptureLayoutPreview();
            File.Copy("Library/LastRailLayoutPreview.png", "Validation/EstacionDelMercado-Right.png", true);
        }
        finally { camera.transform.position = originalPosition; }
        EditorApplication.ExecuteMenuItem("Window/General/Scene");
        var view = SceneView.lastActiveSceneView;
        if (view != null) { view.in2DMode = true; view.LookAt(new Vector3(0, -1.5f, 0), Quaternion.identity, 14, true, true); view.Focus(); view.Repaint(); }
        MarketRepairAudit.Audit();
    }
}
