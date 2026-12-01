using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class LastRailV31Validation
{
    [MenuItem("LAST RAIL/V3.1/Validar estructura (solo lectura)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Sal de Play antes de validar."); return; }
        for (int i=0;i<SceneManager.sceneCount;i++) if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogWarning("Guarda tus escenas antes de validar."); return; }
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var report = new List<string> { "LAST RAIL V3.1 — validación del editor (no prueba de juego)", Application.unityVersion };
        int failures = 0;
        void Check(bool value, string description) { report.Add((value ? "OK " : "ERROR ")+description); if (!value) failures++; }
        try
        {
            foreach (var name in new[]{LastRailCampaign.MenuScene}.Concat(LastRailCampaign.Scenes).Concat(new[]{LastRailCampaign.TrainScene}))
            {
                string path = "Assets/Scenes/"+name+".unity";
                report.Add("\n"+name);
                Check(EditorBuildSettings.scenes.Any(x=>x.enabled && x.path==path),"Escena incluida en Build Settings");
                var scene=SceneManager.GetSceneByPath(path); bool opened=!scene.IsValid()||!scene.isLoaded;
                try
                {
                    if(opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                    Check(LastRailScene.All<Camera>(scene).Length==1,"Una cámara activa");
                    int missing=LastRailScene.All<Transform>(scene,true).Sum(x=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject));
                    Check(missing==0,"Componentes sin scripts perdidos: "+missing);
                    if(name==LastRailCampaign.MenuScene) { Check(LastRailScene.Find<LastRailMenu>(scene)!=null,"Menú"); continue; }
                    if(name==LastRailCampaign.TrainScene) { Check(LastRailScene.Find<TrainJourney>(scene)!=null,"Tren Fénix"); continue; }
                    Check(LastRailScene.All<PlayerController>(scene).Length==1,"Un jugador activo");
                    Check(LastRailScene.All<SupplyPickup>(scene).Length>=3,"Tres o más suministros");
                    Check(LastRailScene.All<V3Parallax>(scene).Length==5,"Cinco capas independientes");
                    var terrain=LastRailScene.Find<V31Terrain>(scene);
                    Check(terrain!=null && terrain.GetComponent<TilemapCollider2D>()!=null,"Terreno compuesto preparado");
                    var map=terrain!=null?terrain.GetComponent<Tilemap>():null;
                    if(map!=null)
                    {
                        int gap=0;
                        for(int x=map.cellBounds.xMin;x<map.cellBounds.xMax;x++)
                        {
                            bool found=false;
                            for(int y=map.cellBounds.yMin;y<map.cellBounds.yMax;y++) if(map.HasTile(new Vector3Int(x,y,0))) { found=true; break; }
                            if(!found)gap++;
                        }
                        Check(gap==0,"Columnas de terreno sin celdas: "+gap);
                    }
                    var follow=LastRailScene.Find<CameraFollow>(scene);
                    Check(follow!=null && follow.Target!=null && follow.LevelLeft<follow.LevelRight,"Objetivo y límites de cámara");
                    if(name==LastRailCampaign.Scenes[0]) Check(LastRailScene.Find<LastRailPrototype>(scene)!=null,"Misión del Mercado");
                    else
                    {
                        var controller=LastRailScene.Find<CampaignStation>(scene);
                        Check(controller!=null,"Control de misión");
                        if(controller!=null)
                        {
                            var data=new SerializedObject(controller);
                            foreach(var field in new[]{"player","contact","exit"}) Check(data.FindProperty(field)?.objectReferenceValue!=null,"Referencia "+field);
                        }
                    }
                    foreach(var mechanism in LastRailScene.All<V3Mechanism>(scene))
                    {
                        var data=new SerializedObject(mechanism);
                        var kind=data.FindProperty("kind");
                        if(kind!=null && kind.enumValueIndex==0) Check(data.FindProperty("linked")?.objectReferenceValue!=null,"Palanca enlazada: "+mechanism.name);
                    }
                }
                catch(System.Exception e) { Check(false,e.ToString()); }
                finally { if(opened && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene,true); }
            }
            string[] palettes={"Mercado","Trigo","Hardware","Central","Genesis"};
            foreach(var palette in palettes)
            {
                var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LastRailV3/TilePalettes/"+palette+".prefab");
                Check(go!=null && go.GetComponentInChildren<Tilemap>(true)!=null,"Tile Palette "+palette);
            }
        }
        finally { if (setup.Any(x=>x.isActive && x.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        Directory.CreateDirectory("Documentacion_V31");
        report.Add("\nComprobaciones fallidas: "+failures);
        File.WriteAllLines("Documentacion_V31/VALIDACION_EDITOR_LOCAL.txt",report);
        if(failures==0) Debug.Log("V3.1: estructura comprobada. Falta jugar la campaña y probar físicas.");
        else Debug.LogError("V3.1: "+failures+" comprobaciones fallidas. Revisa Documentacion_V31/VALIDACION_EDITOR_LOCAL.txt");
    }
}
