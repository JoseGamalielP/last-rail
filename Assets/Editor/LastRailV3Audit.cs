using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
public static class LastRailV3Audit
{
    [MenuItem("LAST RAIL/V3/Validar escenas (solo lectura)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Sal de Play primero."); return; }
        for (int i=0;i<SceneManager.sceneCount;i++) if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogWarning("Guarda tus cambios antes de validar."); return; }
        string[] names={"EstacionDelMercado","CamposDeTrigo","BarrioDeHardware","EstacionCentral","EstacionGenesis"};
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try {
            foreach(var n in names) {
                var path="Assets/Scenes/"+n+".unity";
                var sc=SceneManager.GetSceneByPath(path);
                bool opened=!sc.IsValid() || !sc.isLoaded;
                if(opened) sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                int maps=0, tiles=0, collision=0, mechanisms=0, layers=0, missing=0;
                foreach(var root in sc.GetRootGameObjects()) {
                    foreach(var t in root.GetComponentsInChildren<Tilemap>(false)) { maps++; foreach(var pos in t.cellBounds.allPositionsWithin) if(t.HasTile(pos)) tiles++; }
                    collision+=root.GetComponentsInChildren<TilemapCollider2D>(false).Length;
                    mechanisms+=root.GetComponentsInChildren<V3Mechanism>(false).Length;
                    layers+=root.GetComponentsInChildren<V3Parallax>(false).Length;
                    foreach(var tr in root.GetComponentsInChildren<Transform>(true)) missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                }
                string result=$"{n}: Tilemaps={maps}, celdas={tiles}, colisión={collision}, mecanismos={mechanisms}, parallax={layers}, scripts ausentes={missing}";
                if(maps<6 || collision<1 || mechanisms<1 || layers!=5 || missing>0) Debug.LogError(result); else Debug.Log(result);
                if(opened) EditorSceneManager.CloseScene(sc,true);
            }
        } finally { if (setup != null && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }
}
