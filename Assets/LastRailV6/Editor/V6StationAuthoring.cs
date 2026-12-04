using System;
using System.Linq;
using LastRailV6.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class V6StationAuthoring
{
    public const string RootName = "V6 | Sectores de campaña";
    private const string Kit = "Assets/LastRailV6/ProductionKit/";
    private const string V3 = "Assets/LastRailV3/Art/";
    private const float Y = 32f;
    private static Material lit;
    private sealed class Site
    {
        public readonly string Theme,Title,Exterior,Feature,Furnishing,Note;
        public readonly float Entry,Ground;
        public readonly int Span,Rise;
        public readonly Color Ambient;
        public readonly bool Reverse;
        public Site(string theme,string title,float entry,float ground,int span,int rise,Color ambient,string exterior,string feature,string furnishing,string note,bool reverse)
        {Theme=theme;Title=title;Entry=entry;Ground=ground;Span=span;Rise=rise;Ambient=ambient;Exterior=exterior;Feature=feature;Furnishing=furnishing;Note=note;Reverse=reverse;}
    }
    private static readonly Site[] Sites = {
        new("mercado","Farmacia del Andén",14.5f,-4.35f,18,3,new Color(.95f,.73f,.45f),V3+"Mercado/tienda_toldo.png",V3+"Mercado/puesto_metal.png",V3+"Mercado/cajas.png","Recepción · El altillo guarda el auxilio de reserva. Acceso por la escalera de servicio.",false),
        new("trigo","Henil del Apeadero",11f,-4.35f,16,2,new Color(1f,.81f,.51f),V3+"Trigo/granero.png",V3+"Trigo/pacas.png",V3+"Trigo/cerca.png","Bodega de grano · La reserva se mantiene en el altillo para evitar la humedad.",true),
        new("hardware","Taller de Bombas",13f,-4.35f,20,3,new Color(.51f,.77f,1f),V3+"Hardware/Equipamiento/cuadro_electrico.png",V3+"Hardware/Equipamiento/torno.png",V3+"Hardware/Equipamiento/tuberias.png","Control de bombas · El tablero auxiliar abre el cuarto de repuestos.",false),
        new("central","Oficina de Señales",12f,-4.35f,18,2,new Color(.77f,.84f,1f),V3+"Central/Equipamiento/cabina_boletos.png",V3+"Central/Equipamiento/panel_horarios.png",V3+"Central/Equipamiento/maletas.png","Puesto de señales · La escalera de mantenimiento no conecta con la vía activa.",true),
        new("genesis","Sala de Aislamiento",15.5f,-4.35f,20,3,new Color(.44f,.91f,.85f),V3+"Genesis/Equipamiento/terminal.png",V3+"Genesis/Equipamiento/mesa_laboratorio.png",V3+"Genesis/Equipamiento/capsula_horizontal.png","Control local · El panel abre el armario de contingencia. Nada de aquí sustituye al encargo del ingeniero.",false)
    };

    [MenuItem("LAST RAIL/V6/Autorizar sectores de campaña")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play Mode.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup=EditorSceneManager.GetSceneManagerSetup();
        lit=Load<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        var requested=Environment.GetCommandLineArgs().FirstOrDefault(x=>x.StartsWith("-v6Station="));
        try
        {
            for(int i=0;i<Sites.Length;i++) if(requested==null||requested=="-v6Station="+(i+1)) ApplyOne(i);
        }
        finally
        {
            if(setup.Any(s=>s.isActive&&s.isLoaded&&!string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    private static void ApplyOne(int index)
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+LastRailCampaign.Scenes[index]+".unity");
        if(scene.GetRootGameObjects().Any(r=>r.name==RootName)){Debug.Log("V6 · ya instalado: "+scene.name);return;}
        var p=Sites[index];
        var stage=new GameObject(RootName).transform;
        var exterior=Group(stage,"01 · Umbral en la calle");
        var indoor=Group(stage,"02 · Corte interior");
        indoor.position=new Vector3(p.Entry,Y);
        var house=Group(indoor,"01 · Muros y arquitectura");
        var furnishing=Group(indoor,"02 · Mobiliario");
        var physics=Group(indoor,"03 · Forjados y escalera");
        var switches=Group(indoor,"04 · Mecanismos");
        var lights=Group(indoor,"05 · Luz de sector");
        var tiles=Kit+"Sprites/Tiles/"+p.Theme+"_64/";
        var props=Kit+"Sprites/Props/"+p.Theme+"_props/";
        float half=p.Span/2f;
        int side=p.Reverse?-1:1;
        float X(float x)=>x*side;
        var wallTint=Color.Lerp(Color.white,p.Ambient,.23f);
        for(int x=-p.Span/2-2;x<p.Span/2+2;x++)
        {
            for(int y=-6;y<9;y++)
            {
                bool openRoom=Mathf.Abs(x+.5f)<half && y>=0 && y<p.Rise+3;
                string key = !openRoom ? "wall_plain" : y==p.Rise+2 ? "wall_top" : (x==-p.Span/2||x==p.Span/2-1) ? (x<0?"wall_left_edge":"wall_right_edge") : (x*11+y*7+index)%19==0 ? "wall_variant_b" : "wall_plain";
                Tile(house,key,x+.5f,y+.5f,openRoom ? wallTint : new Color(.26f,.25f,.29f),0);
                if(openRoom && y==1 && x%6==2 && x>-half+1 && x<half-2) Tile(house,index>=2?"vent":"window",x+.5f,y+.5f,Color.white,1);
                if(openRoom && y==p.Rise+1 && x%4==0) Tile(house,index==4?"wall_panel_alt":"wall_panel",x+.5f,y+.5f,new Color(.84f,.85f,.83f),1);
            }
            if(Mathf.Abs(x+.5f)<half) Tile(house,x%7==2?"floor_worn":"floor",x+.5f,-.5f,Color.white,2);
        }
        Solid(physics,"Suelo transitable",0,-.18f,half*2,.36f);
        Solid(physics,"Muro oeste",-half+.08f,3,.18f,8);
        Solid(physics,"Muro este",half-.08f,3,.18f,8);
        float deckStart=-1f, deckEnd=half-1.1f;
        for(float x=deckStart+.5f;x<deckEnd;x++) Tile(house,"platform",X(x),p.Rise-.5f,Color.white,3);
        var deck=Solid(physics,"Altillo · forjado unidireccional",X((deckStart+deckEnd)*.5f),p.Rise-.1f,deckEnd-deckStart,.2f);
        deck.gameObject.AddComponent<V3Surface>();
        int steps=2*p.Rise;
        for(int i=0;i<steps;i++)
        {
            float x=deckStart-steps+i+.5f,y=(i+.5f)*.5f;
            var stair=Picture(house,"Peldaños",tiles+(side==1?"stairs_right":"stairs_left")+".png",new Vector2(X(x),y-.12f),4,Color.white);
            stair.transform.localScale=new Vector3(1,.67f,1);
            var brace=Picture(house,"Zanca",tiles+"floor.png",new Vector2(X(x),y-.60f),3,new Color(.63f,.63f,.64f));
            brace.transform.localScale=new Vector3(1.12f,1,1);
            brace.transform.localRotation=Quaternion.Euler(0,0,side*26.565f);
            if(i%2==0) for(float col=.5f;col < y;col++) Tile(house,"column",X(x),col,new Color(.62f,.63f,.66f),2);
        }
        var slope=Group(physics,"Rampa continua").gameObject.AddComponent<EdgeCollider2D>();
        slope.points=new[]{new Vector2(X(deckStart-steps-.05f),0),new Vector2(X(deckStart-steps),0),new Vector2(X(deckStart+.06f),p.Rise)};
        slope.usedByEffector=true;
        var effector=slope.gameObject.AddComponent<PlatformEffector2D>(); effector.useOneWay=true;effector.useOneWayGrouping=true;effector.surfaceArc=150;

        Prop(furnishing,"Pieza principal",p.Feature,X(2.1f),0,index==1?2.6f:2.35f,4);
        Prop(furnishing,"Equipo de planta",p.Furnishing,X(half-2.15f),0,index==4?2.35f:1.75f,4);
        Prop(furnishing,"Mesa de inspección",props+"desk.png",X(2.4f),p.Rise,1.2f,5);
        Prop(furnishing,"Archivo",props+"shelf.png",X(4.1f),0,1.25f,5);
        Prop(furnishing,"Luminaria inferior",props+"lamp_on.png",X(half-1.2f),0,.55f,5);
        Prop(furnishing,"Radio",props+"radio.png",X(2.4f),p.Rise+.65f,.53f,6);
        var notice=Prop(switches,"Nota del sector",props+"document.png",X(.55f),.55f,.56f,5);
        Mechanism(notice,V3Mechanism.MechanismKind.Document,"Leer indicación",p.Note);

        var exit=Prop(switches,"V6 · Regreso a la estación",props+"door_open.png",X(-half+1.1f),0,1.04f,5);
        var exitSpawn=Group(indoor,"Ancla interior"); exitSpawn.localPosition=new Vector3(X(-half+1.55f),.10f);
        var returnSpawn=Group(exterior,"Ancla de calle"); returnSpawn.position=new Vector3(p.Entry-.55f,p.Ground+.1f);
        var frame=Group(indoor,"Encuadre del corte"); frame.localPosition=new Vector3(0,p.Rise*.5f-.2f);
        var entrance=Prop(exterior,"V6 · Entrada de sector",props+"door_closed.png",p.Entry,p.Ground,1.04f,25);
        Prop(exterior,"Hito de fachada · "+p.Title,p.Exterior,p.Entry-.9f,p.Ground,2.6f,18);
        Passage(entrance,exitSpawn,frame,p.Title,"Entrar · "+p.Title,p.Span/3.4f+.30f);
        Passage(exit,returnSpawn,null,"Regreso a la estación","Salir a la estación",5.5f);

        float doorX=X(half-3.2f), farX=X(half-1.8f);
        var door=Prop(switches,"V6 · Puerta de reserva",props+"door_closed.png",doorX,p.Rise,1f,7);
        var collider=door.gameObject.AddComponent<BoxCollider2D>(); collider.offset=new Vector2(0,.94f);collider.size=new Vector2(.24f,1.88f);
        var access=Mechanism(door,V3Mechanism.MechanismKind.Door,null,null,props+"door_open.png",collider);
        if(index==2||index==4)
        {
            var panel=Prop(switches,"V6 · Corriente auxiliar",props+"generator_off.png",X(1.2f),p.Rise,1.05f,7);
            var relay=Mechanism(panel,V3Mechanism.MechanismKind.Generator,"Restablecer corriente","Corriente de reserva restablecida.",props+"generator_on.png");
            Link(relay,"linked",access); Link(access,"powerSource",relay);
        }
        var cache=Prop(switches,"V6 · Alijo de reserva",props+"crate_closed.png",farX,p.Rise, .80f,7);
        Mechanism(cache,V3Mechanism.MechanismKind.SupplyCrate,"Registrar reserva (+10 salud)",null,props+"crate_open.png");
        // Dark screen is drawn over the storage area and clears when Marco enters. Actors are on a higher sorting layer.
        var veil=Group(indoor,"06 · Frente de reserva (ocultación contextual)");
        for(int row=0;row<2;row++)for(int col=0;col<2;col++)
        {
            var screen=Picture(veil,"Frente",tiles+"wall_panel.png",new Vector2(doorX+side*(.57f+col),p.Rise+.5f+row),9,new Color(.72f,.64f,.59f));
            screen.sortingLayerName="PropsFront";
        }
        var rf=new SerializedObject(veil.gameObject.AddComponent<V6RoomFacade>());
        rf.FindProperty("center").vector2Value=new Vector2(doorX+side*1.2f,p.Rise+.75f);
        rf.FindProperty("size").vector2Value=new Vector2(2.65f,2.5f);rf.ApplyModifiedPropertiesWithoutUndo();

        Light(lights,"Acceso",new Vector2(X(-half+2),2f),p.Ambient,3f,.35f);
        Light(lights,"Puesto",new Vector2(0,2.35f),p.Ambient,4.8f,.47f);
        Light(lights,"Reserva",new Vector2(farX,p.Rise+1.9f),Color.Lerp(p.Ambient,new Color(.67f,.85f,1f),.55f),3.4f,.44f);

        var player=LastRailScene.Find<PlayerController>(scene) ?? throw new InvalidOperationException("No hay Marco en "+scene.name);
        ConfigureAttack(player.gameObject,index);
        var cam=LastRailScene.Find<Camera>(scene);
        if(cam&&!cam.TryGetComponent<AudioSource>(out _))cam.gameObject.AddComponent<AudioSource>().playOnAwake=false;
        RemasteredVisuals.EnsureAmbient(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se pudo guardar "+scene.name);
        Debug.Log("V6 · sector incorporado: "+scene.name+" / "+p.Title);

        void Tile(Transform parent,string id,float x,float y,Color tint,int order) => Picture(parent,id,tiles+id+".png",new Vector2(x,y),order,tint);
    }

    private static void ConfigureAttack(GameObject player,int index)
    {
        if(!player.TryGetComponent<ExpeditionRangedAttack>(out var attack)) attack=player.AddComponent<ExpeditionRangedAttack>();
        var inventory=new SerializedObject(player.GetComponent<ExpeditionInventory>());
        var items=inventory.FindProperty("initialContents");items.arraySize=1;
        var slot=items.GetArrayElementAtIndex(0);slot.FindPropertyRelative("id").stringValue="ammo";slot.FindPropertyRelative("quantity").intValue=6+index*2;
        inventory.ApplyModifiedPropertiesWithoutUndo();
        var fx=new SerializedObject(attack);fx.FindProperty("hudPosition").vector2Value=new Vector2(20,139);
        var source=player.GetComponent<AudioSource>();source.playOnAwake=false;
        fx.FindProperty("audioSource").objectReferenceValue=source;
        fx.FindProperty("shotClip").objectReferenceValue=Load<AudioClip>(Kit+"Audio/switch.wav");
        fx.FindProperty("impactClip").objectReferenceValue=Load<AudioClip>(Kit+"Audio/hit.wav");
        fx.FindProperty("reloadClip").objectReferenceValue=Load<AudioClip>(Kit+"Audio/crate.wav");fx.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Passage(SpriteRenderer renderer,Transform arrival,Transform frame,string location,string label,float zoom)
    {
        Mechanism(renderer,V3Mechanism.MechanismKind.Passage,label,null);
        var data=new SerializedObject(renderer.gameObject.AddComponent<V6InteriorDoorway>());
        data.FindProperty("arrival").objectReferenceValue=arrival;data.FindProperty("framing").objectReferenceValue=frame;
        data.FindProperty("location").stringValue=location;data.FindProperty("orthographicSize").floatValue=zoom;
        data.FindProperty("latch").objectReferenceValue=Load<AudioClip>(Kit+"Audio/door.wav");data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static V3Mechanism Mechanism(SpriteRenderer art,V3Mechanism.MechanismKind kind,string label,string text,string alternate=null,Collider2D solid=null)
    {
        var m=art.gameObject.AddComponent<V3Mechanism>();var so=new SerializedObject(m);
        so.FindProperty("kind").enumValueIndex=(int)kind;so.FindProperty("visual").objectReferenceValue=art;
        so.FindProperty("range").floatValue=1.52f;so.FindProperty("interactionText").stringValue=text??"";
        so.FindProperty("contextualLabel").stringValue=label??"";so.FindProperty("solid").objectReferenceValue=solid;
        if(alternate!=null)so.FindProperty("alternate").objectReferenceValue=Load<Sprite>(alternate);
        so.ApplyModifiedPropertiesWithoutUndo();return m;
    }

    private static void Link(V3Mechanism from,string field,V3Mechanism to){var s=new SerializedObject(from);s.FindProperty(field).objectReferenceValue=to;s.ApplyModifiedPropertiesWithoutUndo();}
    private static T Load<T>(string path) where T:UnityEngine.Object {var a=AssetDatabase.LoadAssetAtPath<T>(path);if(!a)throw new InvalidOperationException("Falta "+path);return a;}
    private static Transform Group(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    private static BoxCollider2D Solid(Transform parent,string name,float x,float y,float width,float height)
    {var t=Group(parent,name);t.localPosition=new Vector3(x,y);var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(width,height);return c;}
    private static SpriteRenderer Picture(Transform parent,string name,string path,Vector2 position,int order,Color tint)
    {var t=Group(parent,name);t.localPosition=position;var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=Load<Sprite>(path);r.sharedMaterial=lit;r.color=tint;r.sortingLayerName="Buildings";r.sortingOrder=order;return r;}
    private static SpriteRenderer Prop(Transform parent,string name,string path,float x,float y,float width,int order)
    {var r=Picture(parent,name,path,new Vector2(x,y),order,Color.white);float scale=width/r.sprite.bounds.size.x;r.transform.localScale=Vector3.one*scale;r.transform.localPosition+=Vector3.up*(-r.sprite.bounds.min.y*scale);return r;}
    private static void Light(Transform parent,string name,Vector2 pos,Color color,float radius,float intensity)
    {
        var t=Group(parent,name);t.localPosition=pos;var l=t.gameObject.AddComponent<Light2D>();l.lightType=Light2D.LightType.Point;l.color=color;l.intensity=intensity;l.pointLightOuterRadius=radius;l.pointLightInnerRadius=.6f;
        var so=new SerializedObject(l);var a=so.FindProperty("m_ApplyToSortingLayers");a.arraySize=1;a.GetArrayElementAtIndex(0).intValue=SortingLayer.NameToID("Buildings");so.ApplyModifiedPropertiesWithoutUndo();
    }
}
