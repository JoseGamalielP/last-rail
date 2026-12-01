using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MarketRepairAudit
{
    static MarketRepairAudit() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists("Tools/market-audit.request")) return;
        File.Delete("Tools/market-audit.request");
        try { Audit(); }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Validation/RepairFailure.txt", e.ToString()); }
    }

    [MenuItem("LAST RAIL/Reparación/Inspeccionar escena sin modificar")]
    public static void Audit()
    {
        var scene = MarketSceneSafety.OpenPreservingChanges();
        Directory.CreateDirectory("Validation");
        var report = new StringBuilder($"{DateTime.Now:O}\nUnity {Application.unityVersion}\nScene {scene.path}; dirty={scene.isDirty}\n");
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                report.AppendLine($"{t.name} parent={t.parent?.name} active={t.gameObject.activeSelf} pos={t.position} scale={t.lossyScale} components={string.Join(",", t.GetComponents<Component>().Select(c => c == null ? "MISSING" : c.GetType().Name))}");
                if (t.TryGetComponent<SpriteRenderer>(out var sr)) report.AppendLine($"  sprite={AssetDatabase.GetAssetPath(sr.sprite)} bounds={sr.bounds} sorting={sr.sortingLayerName}/{sr.sortingOrder}");
                if (t.TryGetComponent<Collider2D>(out var c)) report.AppendLine($"  collider={c.bounds} offset={c.offset} material={c.sharedMaterial} trigger={c.isTrigger}");
                if (t.TryGetComponent<Tilemap>(out var tm)) report.AppendLine($"  cells={tm.cellBounds} usedTiles={tm.GetUsedTilesCount()}");
                if (t.TryGetComponent<Animator>(out var a)) report.AppendLine($"  controller={AssetDatabase.GetAssetPath(a.runtimeAnimatorController)}");
            }
        File.WriteAllText("Validation/SceneAudit.txt", report.ToString());
        Debug.Log("Market audit complete: Validation/SceneAudit.txt");
    }
}
