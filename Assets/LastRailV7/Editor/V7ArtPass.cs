using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class V7ArtPass
{
    const string Original="Assets/LastRailV3/Art/";
    const string EnemyArt="Assets/Art/Catalog/Frames/Enemies/";
    const string Root="V7 · Dirección artística";
    static Material lit, unlit;
    static Sprite soft;

    [MenuItem("LAST RAIL/V7/Aplicar dirección artística")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Sal de Play Mode.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        lit=Load<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        unlit=Load<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
        soft=Gradient();
        for(int i=0;i<5;i++)ApplyStation(i);
    }

    private static void ApplyStation(int i)
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+LastRailCampaign.Scenes[i]+".unity");
        if(scene.GetRootGameObjects().Any(o=>o.name==Root))return;
        var route=LastRailScene.Find<V65Route>(scene);
        var ground=route.GetComponentsInChildren<EdgeCollider2D>().Single();
        var root=new GameObject(Root).transform;
        var sets=Group(root,"01 · Arquitectura de escena");var light=Group(root,"02 · Contraste y luz práctica");
        var story=Group(root,"03 · Señalización");var foreground=Group(root,"04 · Primer plano sin colisión");
        var climate=new[]{new Color(.95f,.61f,.32f),new Color(.93f,.84f,.45f),new Color(.53f,.77f,1),new Color(.66f,.76f,1),new Color(.43f,1,.83f)}[i];
        var depth=new[]{new Color(.78f,.64f,.64f),new Color(.67f,.70f,.59f),new Color(.53f,.64f,.72f),new Color(.57f,.59f,.72f),new Color(.38f,.61f,.69f)}[i];
        float Y(float x)
        {
            var points=ground.points;
            for(int n=1;n<points.Length;n++)if(x<=points[n].x)return Mathf.Lerp(points[n-1].y,points[n].y,Mathf.InverseLerp(points[n-1].x,points[n].x,x));
            return points[^1].y;
        }
        void Set(string file,float x,float width,float lift=0,int order=11,Color? tint=null)
            =>Draw(sets,file,x,Y(x)+lift,width,"Buildings",order,tint??Color.white,lit);
        void Distant(string file,float x,float width,float lift=0)
            =>Draw(sets,file,x,Y(x)+lift,width,"BackgroundMid",5,depth,unlit);
        void Pool(float x,float offset,float radius,Color color,float intensity)
        {
            var t=Group(light,"Luz práctica · "+x);t.position=new Vector3(x,Y(x)+offset,0);
            var l=t.gameObject.AddComponent<Light2D>();l.lightType=Light2D.LightType.Point;l.color=color;l.intensity=intensity;l.pointLightOuterRadius=radius;l.pointLightInnerRadius=.5f;
            var data=new SerializedObject(l);var layers=data.FindProperty("m_ApplyToSortingLayers"); layers.arraySize=3;
            foreach(var (name,slot) in new[]{("Buildings",0),("PropsBack",1),("Characters",2)})layers.GetArrayElementAtIndex(slot).intValue=SortingLayer.NameToID(name);
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        void Mark(float x,float up,string header,string line)
        {
            var go=new GameObject(header,typeof(RectTransform));
            var text=go.AddComponent<TextMeshPro>();text.font=Load<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            text.transform.SetParent(story,false);text.transform.position=new Vector3(x,Y(x)+up,0);
            text.rectTransform.sizeDelta=new Vector2(7,1);text.fontSize=3.3f;text.alignment=TextAlignmentOptions.Center;
            text.color=Color.Lerp(new Color(.94f,.92f,.87f),climate,.3f);
            text.text="<b>"+header+"</b>\n<size=65%>"+line+"</size>";
            text.renderer.sortingLayerName="PropsFront";text.renderer.sortingOrder=4;
            text.transform.localScale=Vector3.one*.77f;
        }
        // Reduce the broad bright seam grid and repeated blocks. Keep every collider and mechanism intact.
        foreach(var r in route.GetComponentsInChildren<SpriteRenderer>())
        {
            if(r.name=="Muro interior")r.color=Color.Lerp(r.color,new Color(.33f,.32f,.33f),.36f);
            if(r.name=="Relleno")
            {
                int row=Mathf.Clamp(Mathf.RoundToInt(Y(r.transform.position.x)-r.transform.position.y-.5f),1,6);
                r.color=Color.Lerp(new Color(.53f,.52f,.53f),new Color(.18f,.19f,.24f),row/6f);
            }
            if(r.name=="Dintel y cubierta")r.color=new Color(.42f,.40f,.38f);
            if(r.name=="lamp_on"&&r.GetComponentInParent<V3Mechanism>()==null)r.enabled=false;
        }

        switch(i)
        {
            case 0:
                Distant("Mercado/callejon",1,21,1.2f);Distant("Mercado/galeria_madera",36,21,.4f);
                Set("Mercado/arco_comercio",14.1f,5.4f,0,12,new Color(.90f,.83f,.75f));
                Set("Mercado/fachada_persiana",18.5f,3.8f,0,11);Set("Mercado/toldo_roto",15.8f,5.7f,2.1f,16);
                Set("Mercado/balcon",31.4f,5.6f,1.25f,14);Set("Mercado/muro_hiedra",34.9f,2.7f,0,13);
                Set("Mercado/puesto_cerrado",52.6f,5.5f,0,14);Set("Mercado/barriles",57.9f,2.2f,0,16);
                Set("Mercado/galeria_arcos",62.4f,7.6f,0,13);Set("Mercado/farol",15.7f,.86f,.1f,20);
                Mark(16,3.8f,"FARMACIA DEL ANDÉN","CONSULTA  /  RESERVA DE VÍA");Mark(54.8f,3.24f,"ALMACÉN DE CARGA","DESPACHO FERROVIARIO");
                Pool(15.5f,1.65f,4,climate,.65f);Pool(32,1.9f,4.6f,climate,.52f);Pool(55,2.8f,4.7f,climate,.62f);
                break;
            case 1:
                Distant("Trigo/arbol_grande",8,13,0);Distant("Trigo/molino",30,12,1.4f);Distant("Trigo/silos",63,18,1.25f);
                Set("Trigo/arbol_seco",12.9f,4.25f,0,9);Set("Trigo/cerca",19.2f,6,0,13);
                Set("Trigo/granero_alto",41.7f,10,0,12,new Color(.85f,.81f,.74f));Set("Trigo/pacas",44.5f,2.5f,0,16);
                Set("Trigo/muro_piedra",59,3.3f,0,10);Set("Trigo/cobertizo",65,7.5f,0,12);Set("Trigo/troncos",68.1f,2f,0,15);
                foreach(float x in new[]{13f,17.7f,26.2f})Draw(foreground,"Trigo/trigo",x,Y(x)-.11f,2.6f,"PropsFront",1,new Color(.70f,.64f,.36f,.61f),lit);
                Mark(41.3f,3.6f,"HENIL","SILO  /  BODEGA DE GRANO");Pool(42,2.1f,5.25f,climate,.48f);Pool(63,1.7f,4f,climate,.48f);
                break;
            case 2:
                Distant("Hardware/chimeneas",8,20,2);Distant("Hardware/fabrica_dientes",37,27,.6f);Distant("Hardware/fabrica_tanques",68,24,1);
                Set("Hardware/fabrica_tuberias",18,11.5f,0,12);Set("Hardware/Equipamiento/prensa",22.9f,2.5f,0,16);
                Set("Hardware/conducto_c",37.7f,6.7f,2.25f,17);Set("Hardware/Equipamiento/cuadro_electrico",40,2.4f,0,15);
                Set("Hardware/Equipamiento/depositos",49.5f,4.5f,0,16);Set("Hardware/fabrica_porton",63.7f,8.3f,0,12);
                Mark(42,3.8f,"CONTROL DE BOMBAS","RELÉ AUXILIAR  /  LÍNEA DE SERVICIO");Pool(18,2.4f,5,new Color(1,.59f,.32f),.58f);Pool(43,2.5f,5,climate,.60f);Pool(66,1.95f,4.5f,climate,.48f);
                break;
            case 3:
                Distant("Central/torre_reloj",11,7,2);Distant("Central/cubierta_vitral",65,26,1.7f);
                Set("Central/vidriera",16.2f,5,1.4f,15);Set("Central/columnas",22.1f,3,0,14);
                Set("Central/tunel_piedra",36.5f,7.2f,0,12);Set("Central/tunel_metal",46,8,0,13);
                Set("Central/Equipamiento/cabina_control",66.4f,3.5f,0,15);Set("Central/vagon_abandono",77,11,0,14);Set("Central/poste_senal",70.8f,.87f,0,19);
                Mark(43.8f,3.4f,"TÚNEL DE CONTROL","VÍA BAJA  /  ACCESO RESTRINGIDO");Pool(41,2f,4.5f,climate,.62f);Pool(47.2f,1.9f,4.9f,new Color(.90f,.64f,.39f),.49f);Pool(66,2f,4.7f,climate,.55f);
                break;
            case 4:
                Distant("Genesis/torre_antena",9,13,2.7f);Distant("Genesis/reactores",69,24,.9f);
                Set("Genesis/laboratorio",18.4f,9.2f,0,12);Set("Genesis/servidores_altos",24.8f,4,0,14);
                Set("Genesis/capsula_rotura",38,3.4f,0,16);Set("Genesis/raices_infectadas",43.8f,4,0,14);
                Set("Genesis/tuberia",50.5f,6.4f,2.25f,16);Set("Genesis/ventanal",62.4f,6,0,13);
                Set("Genesis/reactor",73.2f,8.3f,0,13);Set("Genesis/Equipamiento/consola_control",75.8f,2.9f,0,17);
                Mark(39,3.7f,"CUARENTENA","AISLAMIENTO  /  PROTOCOLO DE CONTENCIÓN");Mark(74,4.25f,"NÚCLEO GÉNESIS","CONTROL DE RED");
                Pool(39,1.9f,5.1f,new Color(.96f,.38f,.31f),.56f);Pool(50,2.3f,4,climate,.59f);Pool(74,2.9f,6.4f,climate,.7f);
                break;
        }
        var fills=route.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name=="Relleno").ToArray();
        if(fills.Length>0)
        {
            var left=fills.Min(r=>r.transform.position.x)-1;var right=fills.Max(r=>r.transform.position.x)+1;
            var t=Group(foreground,"Gradiente de contacto · subsuelo");
            t.position=new Vector3((left+right)*.5f,Y(0)-5.3f);t.localScale=new Vector3((right-left)/soft.bounds.size.x,6/soft.bounds.size.y,1);
            var gr=t.gameObject.AddComponent<SpriteRenderer>();gr.sprite=soft;gr.sharedMaterial=unlit;gr.sortingLayerName="Street";gr.sortingOrder=4;gr.color=new Color(.07f,.08f,.115f,.48f);
        }
        var player=LastRailScene.Find<PlayerController>(scene);var skin=player.gameObject.AddComponent<V7ActorArt>();
        skin.step=Load<AudioClip>("Assets/LastRailV6/ProductionKit/Audio/step.wav");
        if(player.TryGetComponent<LastRailV6.Combat.ExpeditionRangedAttack>(out var ranged))
        {
            var settings=new SerializedObject(ranged);
            settings.FindProperty("hudPosition").vector2Value=new Vector2(21,79);
            settings.FindProperty("muzzleArt").objectReferenceValue=Load<Sprite>("Assets/Art/ExpansionPack/Objetos_Bloque_03/14_Efectos/FX_chispas_03.png");
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        if(i==0)
        {
            var market=LastRailScene.Find<LastRailPrototype>(scene);
            var config=new SerializedObject(market);config.FindProperty("presentationV7").boolValue=true;config.ApplyModifiedPropertiesWithoutUndo();
        }
        var look=LastRailScene.Find<CameraFollow>(scene);look.lookAhead=1.01f;
        var camera=look.GetComponent<Camera>();camera.orthographicSize=4.6f;
        int j=0;
        foreach(var enemy in LastRailScene.All<EnemyController>(scene).OrderBy(e=>e.transform.position.x))
        {
            // Read the existing authored identity before choosing frames; no prefab swap or collider edits.
            var family=enemy.name.Contains("francotirador",StringComparison.OrdinalIgnoreCase)?"crow_sniper":enemy.name.Contains("Cuervo",StringComparison.OrdinalIgnoreCase)?"the_crow_boss":
                i==4&&j>=3?"colossal_mutant":i==4||enemy.name.Contains("espore",StringComparison.OrdinalIgnoreCase)?"spore_enemy":
                i>=2&&j>0?"crow_bandit":j%3==2?"colossal_mutant":"infected_walker";
            SkinEnemy(enemy,family,j%3);j++;
        }
        RemasteredVisuals.EnsureAmbient(scene);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("V7 ART: "+scene.name);
    }

    private static void SkinEnemy(EnemyController enemy,string family,int variant)
    {
        if(!enemy.TryGetComponent<SpriteRenderer>(out var _))return;
        var art=enemy.gameObject.AddComponent<V7ActorArt>();var path=EnemyArt+family+"/";
        art.idle=Load<Sprite>(path+"profile_idle.png");art.gait=Load<Sprite>(path+"walk.png");art.brace=Load<Sprite>(path+"attack_a.png");art.impact=Load<Sprite>(path+"hurt.png");art.down=Load<Sprite>(path+"defeated.png");
        art.height=family=="colossal_mutant"?1.68f:variant==1?1.38f:1.24f;
        art.tone=family=="infected_walker"?(variant==1?new Color(.80f,.93f,.89f):new Color(.79f,.82f,.73f)):Color.white;
    }

    private static Sprite Gradient()
    {
        const string path="Assets/LastRailV7/Sombra Vertical.asset";
        var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old)return old;
        var tex=new Texture2D(8,64,TextureFormat.RGBA32,false);tex.name="Sombra Vertical";tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<64;y++)for(int x=0;x<8;x++)tex.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(1-y/63f,1.5f)));
        tex.Apply();var sprite=Sprite.Create(tex,new Rect(0,0,8,64),new Vector2(.5f,.5f),1);sprite.name="Gradiente";
        AssetDatabase.CreateAsset(sprite,path);AssetDatabase.AddObjectToAsset(tex,sprite);AssetDatabase.SaveAssets();
        return sprite;
    }
    private static void Draw(Transform parent,string id,float x,float y,float width,string layer,int order,Color color,Material mat)
    {
        var sprite=Load<Sprite>(Original+id+".png");var t=Group(parent,System.IO.Path.GetFileName(id));
        float k=width/sprite.bounds.size.x;t.position=new Vector3(x,y-sprite.bounds.min.y*k,0);t.localScale=Vector3.one*k;
        var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=mat;r.sortingLayerName=layer;r.sortingOrder=order;r.color=color;
    }
    private static Transform Group(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    private static T Load<T>(string path)where T:UnityEngine.Object
    {var a=AssetDatabase.LoadAssetAtPath<T>(path);return a?a:throw new InvalidOperationException("Falta "+path);}
}
