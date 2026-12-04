using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The lab is an art sandbox; this pass preserves its authored physics and the existing scene GUID.
public static class V6MarketLabArtPass
{
    private const string RootName = "V6 · Acabados comerciales";
    private const string MarketArt = "Assets/LastRailV3/Art/Mercado/";

    [MenuItem("LAST RAIL/V6/Aplicar acabados del laboratorio")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(V6MarketLabAuthoring.ScenePath);
        if (scene.GetRootGameObjects().Any(r => r.name == RootName)) return;
        var material = Load<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        var root = new GameObject(RootName).transform;
        var cutaway = new GameObject("Fachada comercial · corte al entrar").transform;
        cutaway.SetParent(root, false);
        var controller = new SerializedObject(cutaway.gameObject.AddComponent<V6RoomFacade>());
        controller.FindProperty("center").vector2Value = new Vector2(-.55f, -.34f);
        controller.FindProperty("size").vector2Value = new Vector2(9.2f, 5.1f);
        controller.ApplyModifiedPropertiesWithoutUndo();
        Place(cutaway, "Fachada con dinteles y cubierta", "galeria_arcos", new Vector2(-.49f,-3f), 9.03f, 15, "PropsFront", Color.white);
        Place(root, "Lateral de mampostería", "fachada_persiana", new Vector2(-4.45f,-3f), 1.34f, 2, "Buildings", new Color(.85f,.80f,.73f));
        Place(root, "Rótulo del comercio", "cartel_viejo", new Vector2(-4.53f,-.83f), 1.33f, 18, "PropsFront", Color.white);
        Place(root, "Reserva de mercancía", "cajas", new Vector2(2.4f,-3f), 1.05f, 5, "Buildings", Color.white);
        Place(root, "Material apilado bajo la escalera", "barriles", new Vector2(5.0f,-3f), 1.12f, 3, "Buildings", new Color(.85f,.82f,.79f));
        Place(root, "Rellano · unión con baranda", "balcon", new Vector2(3.78f,-.21f), .86f, 4, "Buildings", new Color(.86f,.79f,.70f));
        Place(root, "Canalón y pared lateral", "muro_hiedra", new Vector2(3.55f,-3f), .85f, 3, "Buildings", new Color(.80f,.75f,.68f));
        RemasteredVisuals.EnsureAmbient(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar el acabado del laboratorio.");
        Debug.Log("V6 MarketLab: fachada original detallada, corte contextual y apoyos de escalera instalados.");

        void Place(Transform parent,string name,string key,Vector2 basePosition,float width,int order,string layer,Color color)
        {
            var sprite=Load<Sprite>(MarketArt+key+".png");
            var go = new GameObject(name);go.transform.SetParent(parent,false);
            float scale=width/sprite.bounds.size.x;
            go.transform.localScale=Vector3.one*scale;
            go.transform.localPosition=new Vector3(basePosition.x-sprite.bounds.center.x*scale,basePosition.y-sprite.bounds.min.y*scale);
            var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=material;r.sortingLayerName=layer;r.sortingOrder=order;r.color=color;
        }
    }

    private static T Load<T>(string path) where T:UnityEngine.Object
    {
        var asset=AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new InvalidOperationException(path);
    }
}
