using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Read-only scene checks. Does not mark, save, or apply any scene/prefab changes.
public static class LastRailV2Validation
{
    [MenuItem("LAST RAIL/V2/Validar escenas (solo lectura)")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Sal del modo Play para validar las escenas.");
            return;
        }
        var report = new List<string>();
        int errors = 0;
        void Check(bool result, string message)
        {
            report.Add((result ? "OK " : "ERROR ") + message);
            if (!result) errors++;
        }
        string[] scenes = new[] { LastRailCampaign.MenuScene }.Concat(LastRailCampaign.Scenes).Concat(new[] { LastRailCampaign.TrainScene }).ToArray();
        var active = SceneManager.GetActiveScene();
        foreach (var name in scenes)
        {
            string path = "Assets/Scenes/" + name + ".unity";
            Check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == path), name + " en Build Settings");
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = false;
            try
            {
                if (!scene.IsValid() || !scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }
                report.Add("\n" + name);
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var obj in root.GetComponentsInChildren<Transform>(true))
                        Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj.gameObject) == 0, obj.name + " sin scripts faltantes");
                Check(LastRailScene.All<Camera>(scene).Length == 1, "una cámara activa");
                if (name == LastRailCampaign.MenuScene) Check(LastRailScene.Find<LastRailMenu>(scene) != null, "menú principal");
                else if (name == LastRailCampaign.TrainScene) Check(LastRailScene.Find<TrainJourney>(scene) != null, "gestión del Tren Fénix");
                else
                {
                    Check(LastRailScene.All<PlayerController>(scene).Length == 1, "un Marco");
                    Check(LastRailScene.All<SupplyPickup>(scene).Length >= 3, "al menos 3 suministros");
                    Check(LastRailScene.All<EnemyController>(scene).Length > 0, "enemigos");
                    Check(LastRailScene.All<Collider2D>(scene).Length >= 4, "colisiones de entorno");
                    if (name == LastRailCampaign.Scenes[0]) Check(LastRailScene.Find<LastRailPrototype>(scene) != null, "tutorial original");
                    else
                    {
                        var controller = LastRailScene.Find<CampaignStation>(scene);
                        Check(controller != null, "control de estación");
                        if (controller != null)
                        {
                            var serialized = new SerializedObject(controller);
                            foreach (string field in new[] { "player", "contact", "exit" })
                                Check(serialized.FindProperty(field).objectReferenceValue != null, "referencia " + field);
                        }
                    }
                }
            }
            catch (System.Exception e) { errors++; report.Add("ERROR " + e); }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            }
        }
        Directory.CreateDirectory("Documentacion_V2");
        string resultPath = "Documentacion_V2/VALIDACION_EDITOR_LOCAL.txt";
        File.WriteAllLines(resultPath, report);
        if (errors == 0) Debug.Log("LAST RAIL V2: validación de estructura aprobada. No equivale a una prueba de juego. " + resultPath);
        else Debug.LogError("LAST RAIL V2: " + errors + " comprobaciones estructurales fallidas. " + resultPath);
    }
}
