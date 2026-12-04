using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class V6MarketLabAuthoring
{
    public const string ScenePath = "Assets/LastRailV6/MarketLab/Mercado_DosPlantas_V6.unity";
    private const string Kit = "Assets/LastRailV6/ProductionKit/";
    private const string Tiles = Kit+"Sprites/Tiles/mercado_64/";
    private const string Props = Kit+"Sprites/Props/mercado_props/";
    private const float Ground = -3f;

    [MenuItem("LAST RAIL/V6/Crear o abrir laboratorio de Mercado")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) && Array.IndexOf(Environment.GetCommandLineArgs(),"-v6-rebuild-lab") < 0)
        { EditorSceneManager.OpenScene(ScenePath); return; }
        var lit = ByGuid<Material>("a97c105638bdf8b4a8650670310a4cd3");
        var unlit = ByGuid<Material>("9dfc825aed78fcd4ba02077103263b40");
        var sky = ByGuid<Sprite>("6819d29e3c1f5f1a96a558b93532ae2e");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root = new GameObject("Mercado V6 · Corte comercial").transform;
        var structure = CreateGroup("01 | Fachada y corte",root);
        var fittings = CreateGroup("02 | Tienda, trastienda y oficina",root);
        var route = CreateGroup("03 | Física y retorno",root);
        var objective = CreateGroup("04 | Suministros y mecanismos",root);
        var lights = CreateGroup("05 | Iluminación",root);

        var view = new GameObject("Main Camera").AddComponent<Camera>();
        view.gameObject.AddComponent<AudioListener>();
        view.tag = "MainCamera"; view.orthographic = true; view.orthographicSize = 6.25f;
        view.transform.position = new Vector3(0,.1f,-10); view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.22f,.15f,.19f);
        var bg = Draw(view.transform,"Atardecer original",sky,new Vector2(0,0),"BackgroundFar",0,Color.white,unlit);
        bg.transform.localPosition = new Vector3(0,0,9);
        bg.transform.localScale = Vector3.one * Mathf.Max(24f/sky.bounds.size.x,13f/sky.bounds.size.y);

        // Stone base and slab align to y=-3; the colliders are continuous, independent of the visual chips.
        for (int x=-12; x<12; x++)
        {
            for (int y=-7;y<-3;y++)
                Tile(structure,x,y,"wall_plain","Street",new Color(.54f,.49f,.50f));
            Tile(structure,x,-4,x==-5 || x==8 ? "floor_worn" : "floor","Street",Color.white,2);
        }
        Solid(route,"Suelo continuo",new Vector2(0,Ground-.4f),new Vector2(24,.8f));
        Solid(route,"Límite oeste",new Vector2(-10.55f,0),new Vector2(.25f,8));
        Solid(route,"Límite este",new Vector2(10.55f,0),new Vector2(.25f,8));

        // Different functions read as different rooms rather than repeating one façade.
        for (int x=-5;x<4;x++)
        {
            for (int y=-3;y<3;y++)
            {
                if (x==-5 && y< -1) continue; // cutaway opening
                var color = y >= 0 ? new Color(.68f,.71f,.73f) : x >= 0 ? new Color(.70f,.59f,.49f) : new Color(.87f,.80f,.70f);
                string key = x == -5 ? "wall_left_edge" : x == 3 ? "wall_right_edge" : "wall_plain";
                if ((x==-3 && y==1)||(x==1 && y==1)||(x==-2 && y==-2)) Tile(structure,x,y,"window","Buildings",Color.white,1);
                if (key=="wall_plain" && ((x==-4 && y==-1)||(x==2 && y==2))) key="wall_variant_a";
                Tile(structure,x,y,key,"Buildings",color);
            }
            Tile(structure,x,-1,"platform","Buildings",new Color(.94f,.86f,.73f),2);
        }
        for(int x=-6;x<=4;x++)
            Draw(structure,"Cubierta",Load<Sprite>(Tiles+"roof.png"),new Vector2(x+.5f,2.87f),"Buildings",2,new Color(.76f,.66f,.56f),lit);
        Solid(route,"Forjado, superficie y=0",new Vector2(-.5f,-.10f),new Vector2(9f,.2f));
        // West service stair/landing gives a second ground connection, separate from the street door.
        Draw(structure,"Rellano de servicio",Load<Sprite>(Tiles+"platform.png"),new Vector2(-6.25f,-2.5f),"Buildings",3,Color.white,lit);
        Draw(structure,"Ménsula del rellano",Load<Sprite>(Tiles+"column.png"),new Vector2(-6.25f,-2.5f),"Buildings",1,new Color(.72f,.61f,.52f),lit);
        Solid(route,"Rellano oeste · y=-1.5",new Vector2(-6.25f,-1.6f),new Vector2(1f,.2f));
        for (int i=0;i<6;i++)
        {
            float x=4.5f+i;
            // Each module's visible tread is aligned to the continuous ramp underneath it.
            var step = Draw(structure,"Tramo de escalera",Load<Sprite>(Tiles+"stairs_left.png"),new Vector2(x,-.25f-i*.5f-.18f),"Buildings",3,new Color(.85f,.77f,.67f),lit);
            step.transform.localScale = new Vector3(1,.67f,1);
            var brace = Draw(structure,"Zanca de apoyo",Load<Sprite>(Tiles+"floor.png"),new Vector2(x,-.25f-i*.5f-.72f),"Buildings",2,new Color(.65f,.53f,.45f),lit);
            brace.transform.localScale = new Vector3(1.12f,1f,1);
            brace.transform.localRotation=Quaternion.Euler(0,0,-26.565f);
            if(i%2==0) for(int y=-3;y+.5f<-.5f-i*.5f;y++) Tile(structure,(int)x,y,"column","Buildings",new Color(.65f,.59f,.52f));
        }
        var stair = CreateGroup("Escalera · pendiente continua",route).gameObject.AddComponent<EdgeCollider2D>();
        stair.points = new[] {new Vector2(3.92f,0f),new Vector2(4f,0f),new Vector2(10f,Ground),new Vector2(10.1f,Ground)};
        var stairEffector = stair.gameObject.AddComponent<PlatformEffector2D>();
        stairEffector.useOneWay = true; stairEffector.useOneWayGrouping = true; stairEffector.surfaceArc = 155f;
        stair.usedByEffector = true;

        Fit("Mostrador", "counter",-3.15f,Ground,1.35f);
        Fit("Estantería de exposición", "shelf",-1.2f,Ground,1.05f);
        Fit("Armario de trastienda", "locker_closed",.65f,Ground,1.1f);
        Fit("Mesa de recepción", "desk",2.75f,Ground,1.12f);
        Fit("Mesa de la oficina", "desk",1.0f,0,1.12f);
        Fit("Radio de la oficina", "radio",1.05f,.68f,.53f);
        Fit("Banco de trabajo", "bench",-3.65f,0,1.25f);
        Fit("Lámpara del andén", "lamp_on",-7.7f,Ground,1.26f);
        var originalStall = Load<Sprite>("Assets/LastRailV3/Art/Mercado/puesto_tela.png");
        var canopy = Draw(structure,"Puesto original junto a la entrada",originalStall,new Vector2(-7.65f,Ground),"Buildings",-1,new Color(.89f,.86f,.81f),lit);
        float stallScale = 2.5f/originalStall.bounds.size.x;
        canopy.transform.localScale = Vector3.one*stallScale;
        canopy.transform.position -= Vector3.up * originalStall.bounds.min.y * stallScale;

        var door = CreateProp(objective,"Puerta de calle","door_closed",-4.95f,Ground,1.09f,5);
        var doorCollider = door.gameObject.AddComponent<BoxCollider2D>(); doorCollider.offset = new Vector2(0,.94f); doorCollider.size = new Vector2(.31f,1.88f);
        var doorMechanism = Mechanism(door,V3Mechanism.MechanismKind.Door,"door_open",doorCollider);
        var crate = CreateProp(objective,"Alijo opcional","crate_closed",-2.6f,0,1f,5);
        var cache = Mechanism(crate,V3Mechanism.MechanismKind.SupplyCrate,"crate_open",null);
        var food = Supply("Provisiones", "food_supplies",-2.2f,Ground,SupplyKind.Food);
        var med = Supply("Botiquín", "medical_kit",2f,0,SupplyKind.Medkit);
        var fuel = Supply("Combustible", "fuel_can",3.35f,Ground,SupplyKind.Fuel);

        RemasteredVisuals.EnsureAmbient(scene);
        LocalLight("Andén · farol",-7.45f,-1.2f,3.0f,new Color(1f,.66f,.39f),.36f);
        LocalLight("Tienda · ámbar",-2.65f,-.95f,3.8f,new Color(1f,.72f,.43f),.36f);
        LocalLight("Oficina · luz fría",.75f,2.6f,3.9f,new Color(.73f,.85f,1f),.27f);

        var actor = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Level1/Prefabs/Marco.prefab"), scene);
        actor.transform.position = new Vector3(-8.35f,Ground+.07f,0);
        var actorSprite = actor.GetComponent<SpriteRenderer>();
        actorSprite.sortingLayerName="Characters"; actorSprite.sharedMaterial=lit;
        var system = CreateGroup("00 | Recorrido QA sin guardado",root).gameObject;
        var sfx = system.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.volume=.3f;
        var settings = new SerializedObject(system.AddComponent<V6MarketLab>());
        settings.FindProperty("player").objectReferenceValue = actor.GetComponent<PlayerController>();
        Assign(settings,"packages",food,med,fuel); Assign(settings,"mechanisms",doorMechanism,cache);
        settings.FindProperty("sound").objectReferenceValue = sfx;
        foreach(var pair in new[]{("pickup","pickup"),("door","door"),("box","crate")})
            settings.FindProperty(pair.Item1).objectReferenceValue = Load<AudioClip>(Kit+"Audio/"+pair.Item2+".wav");
        settings.ApplyModifiedPropertiesWithoutUndo();
        if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("No se pudo guardar el laboratorio V6");
        Debug.Log("V6: laboratorio guardado fuera de Build Settings.");

        void Tile(Transform parent,int x,int y,string id,string layer,Color tint,int order=0) =>
            Draw(parent,id,Load<Sprite>(Tiles+id+".png"),new Vector2(x+.5f,y+.5f),layer,order,tint,lit);
        void Fit(string name,string sprite,float x,float y,float scale) => CreateProp(fittings,name,sprite,x,y,scale,3);
        SpriteRenderer CreateProp(Transform parent,string name,string sprite,float x,float y,float scale,int order)
        {
            var r = Draw(parent,name,Load<Sprite>(Props+sprite+".png"),new Vector2(x,y),"Buildings",order,Color.white,lit);
            r.transform.localScale=Vector3.one*scale;
            return r;
        }
        V3Mechanism Mechanism(SpriteRenderer art,V3Mechanism.MechanismKind kind,string alternate,Collider2D collider)
        {
            var component = art.gameObject.AddComponent<V3Mechanism>();
            var config = new SerializedObject(component);
            config.FindProperty("kind").enumValueIndex = (int)kind;
            config.FindProperty("visual").objectReferenceValue = art;
            config.FindProperty("solid").objectReferenceValue = collider;
            config.FindProperty("alternate").objectReferenceValue = Load<Sprite>(Props+alternate+".png");
            config.FindProperty("range").floatValue=1.45f;
            config.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }
        SupplyPickup Supply(string name,string sprite,float x,float y,SupplyKind kind)
        {
            var art = Draw(objective,name,Load<Sprite>("Assets/Resources/LastRail/Modern/Props/"+sprite+".png"),new Vector2(x,y+.28f),"PropsFront",3,Color.white,lit);
            art.transform.localScale = Vector3.one * (.53f / Mathf.Max(art.sprite.bounds.size.x,art.sprite.bounds.size.y));
            var item = art.gameObject.AddComponent<SupplyPickup>(); item.Kind=kind; return item;
        }
        void LocalLight(string name,float x,float y,float radius,Color color,float intensity)
        {
            var light = CreateGroup(name,lights).gameObject.AddComponent<Light2D>();
            light.transform.position = new Vector3(x,y,0);
            light.lightType=Light2D.LightType.Point; light.color=color; light.intensity=intensity;
            light.pointLightOuterRadius=radius; light.pointLightInnerRadius=.6f;
            var config=new SerializedObject(light); var layers=config.FindProperty("m_ApplyToSortingLayers");
            layers.arraySize=1; layers.GetArrayElementAtIndex(0).intValue=SortingLayer.NameToID("Buildings");
            config.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void Assign(SerializedObject o,string name,params UnityEngine.Object[] references)
    {
        var p=o.FindProperty(name);p.arraySize=references.Length;
        for(int i=0;i<references.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=references[i];
    }
    private static T Load<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) is T asset && asset ? asset : throw new InvalidOperationException(path);
    private static T ByGuid<T>(string guid) where T:UnityEngine.Object => Load<T>(AssetDatabase.GUIDToAssetPath(guid));
    private static Transform CreateGroup(string name,Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent,false); return go.transform; }
    private static void Solid(Transform parent,string name,Vector2 position,Vector2 size)
    {
        var t=CreateGroup(name,parent);t.position=position;t.gameObject.AddComponent<BoxCollider2D>().size=size;
    }
    private static SpriteRenderer Draw(Transform parent,string name,Sprite art,Vector2 position,string layer,int order,Color tint,Material material)
    {
        var t=CreateGroup(name,parent);t.localPosition=position;var r=t.gameObject.AddComponent<SpriteRenderer>();
        r.sprite=art;r.sortingLayerName=layer;r.sortingOrder=order;r.color=tint;r.sharedMaterial=material;return r;
    }
}
