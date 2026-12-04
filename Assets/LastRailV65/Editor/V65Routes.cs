using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// An editor-only rebuild. Actors keep their scene references; the authored route is ordinary scene geometry.
public static class V65Routes
{
    const string RootName = "V6.5 • Recorrido de campaña";
    const string A = "Assets/LastRailV3/Art/";
    const string K = "Assets/LastRailV6/ProductionKit/Sprites/Props/";
    const float BaseY = -4.35f;
    static Material lit;
    static PhysicsMaterial2D slide;
    static int solidLayer, platformLayer, propLayer;

    private sealed class Plan
    {
        public readonly string Terrain, Theme;
        public readonly int Left, Right, Start, Contact, Exit;
        public readonly int[] Supplies, Enemies;
        public readonly Vector2[] Grade;
        public Plan(string terrain,string theme,int left,int right,int start,int contact,int exit,int[] supplies,int[] enemies,params Vector2[] grade)
        {Terrain=terrain;Theme=theme;Left=left;Right=right;Start=start;Contact=contact;Exit=exit;Supplies=supplies;Enemies=enemies;Grade=grade;}
        public float Ground(float x)
        {
            for(int i=1;i<Grade.Length;i++) if(x<=Grade[i].x)
                return BaseY+Mathf.Lerp(Grade[i-1].y,Grade[i].y,Mathf.InverseLerp(Grade[i-1].x,Grade[i].x,x));
            return BaseY+Grade[^1].y;
        }
    }
    static Vector2 G(float x,float y)=>new Vector2(x,y);
    // Heights follow the traversal, not the facade. No two stations share a grade, spacing or silhouette.
    private static readonly Plan[] Plans = {
        new("01_Mercado","mercado",-16,66,-9,-5,-11,new[]{16,32,55},new[]{24,44,60},G(-16,0),G(4,0),G(8,1),G(20,1),G(25,3),G(36,3),G(42,0),G(66,0)),
        new("02_Campos_de_Trigo","trigo",-8,76,0,4,71,new[]{20,42,63},new[]{28,55,68},G(-8,0),G(12,0),G(17,-1),G(25,-1),G(31,1),G(35,1),G(39,3),G(47,3),G(55,-2),G(66,-2),G(72,0),G(76,0)),
        new("03_Barrio_Hardware","hardware",-8,79,0,5,75,new[]{18,43,65},new[]{24,48,67,73},G(-8,0),G(13,0),G(18,-2),G(27,-2),G(35,2),G(48,2),G(54,0),G(59,0),G(65,1),G(79,1)),
        new("04_Estacion_Central","central",-10,86,0,5,80,new[]{18,43,66},new[]{31,48,57,68,76},G(-10,0),G(11,0),G(15,1),G(23,1),G(35,-3),G(51,-3),G(62,0),G(70,0),G(74,1),G(86,1)),
        new("05_Genesis","genesis",-8,92,0,5,86,new[]{21,50,74},new[]{29,44,57,67,79,83},G(-8,0),G(12,0),G(18,-1),G(27,-1),G(33,-3),G(43,-3),G(52,1),G(59,1),G(65,3),G(76,3),G(83,0),G(92,0))
    };

    [MenuItem("LAST RAIL/V6.5/Construir recorridos")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Usa Edit Mode.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        lit=Load<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        PrepareLayers();
        var requested=Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith("-station="));
        for(int i=0;i<Plans.Length;i++)if(requested==null||requested=="-station="+(i+1))Rewrite(i);
        AssetDatabase.SaveAssets();
    }

    private static void PrepareLayers()
    {
        var tags=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").First();
        var state=new SerializedObject(tags);var names=state.FindProperty("layers");
        foreach(var label in new[]{"LR Actor","LR Enemy","LR Solid","LR Platform","LR Interaction","LR Projectile","LR Hazard","LR Decoration"})
        {
            if(Enumerable.Range(0,names.arraySize).Any(i=>names.GetArrayElementAtIndex(i).stringValue==label))continue;
            int i=Enumerable.Range(8,names.arraySize-8).First(n=>string.IsNullOrEmpty(names.GetArrayElementAtIndex(n).stringValue));
            names.GetArrayElementAtIndex(i).stringValue=label;
        }
        state.ApplyModifiedPropertiesWithoutUndo();
        solidLayer=LayerMask.NameToLayer("LR Solid");platformLayer=LayerMask.NameToLayer("LR Platform");propLayer=LayerMask.NameToLayer("LR Decoration");
        if(solidLayer<0||platformLayer<0||propLayer<0)throw new InvalidOperationException("No se cargaron las capas nuevas.");
        const string materialPath="Assets/LastRailV65/SueloSinFriccion.physicsMaterial2D";
        slide=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(materialPath);
        if(!slide){slide=new PhysicsMaterial2D("Suelo continuo V65"){friction=0,bounciness=0};AssetDatabase.CreateAsset(slide,materialPath);}
    }

    private static void Rewrite(int i)
    {
        var p=Plans[i];var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+LastRailCampaign.Scenes[i]+".unity");
        if(scene.GetRootGameObjects().Any(o=>o.name==RootName)){Debug.Log("V65 ya instalado: "+scene.name);return;}
        var roots=scene.GetRootGameObjects();
        var player=LastRailScene.Find<PlayerController>(scene);
        var camera=LastRailScene.Find<Camera>(scene);
        MonoBehaviour controller = i==0 ? LastRailScene.Find<LastRailPrototype>(scene) : LastRailScene.Find<CampaignStation>(scene);
        if(!player||!camera||!controller)throw new InvalidOperationException("Faltan actores en "+scene.name);
        var references=new SerializedObject(controller);
        var contact=references.FindProperty(i==0?"npc":"contact").objectReferenceValue as Transform;
        var exit=i==0?null:references.FindProperty("exit").objectReferenceValue as Transform;
        var targets=LastRailScene.All<SupplyPickup>(scene).OrderBy(s=>s.transform.position.x).ToArray();
        var enemies=LastRailScene.All<EnemyController>(scene).OrderBy(e=>e.transform.position.x).ToArray();
        var backgrounds=LastRailScene.All<V3Parallax>(scene,true).Where(b=>b.gameObject.activeInHierarchy).ToArray();
        var globals=LastRailScene.All<Light2D>(scene).Where(l=>l.isActiveAndEnabled&&l.lightType==Light2D.LightType.Global).ToArray();
        var hud=LastRailScene.All<Canvas>(scene).Where(c=>!c.transform.IsChildOf(player.transform)&&(!contact||!c.transform.IsChildOf(contact))).ToArray();
        var historicGate=i==4?LastRailScene.Named(scene,"Compuerta de acceso opcional"):null;
        var historicCache=i==4?LastRailScene.All<V3Mechanism>(scene).FirstOrDefault(m=>m.name=="Auxilio de exploración [E]"&&m.transform.position.x>70f&&m.transform.position.x<71f):null;
        if(!contact||targets.Length!=3)throw new InvalidOperationException("Se esperaban contacto y 3 suministros: "+scene.name);

        var root=new GameObject(RootName).transform;
        var actors=Group(root,"01 Actores, suministros y salida");var system=Group(root,"02 Cámara, misión y HUD");
        var sky=Group(root,"03 Parallax original");var path=Group(root,"04 Terreno y masa");
        var architecture=Group(root,"05 Arquitectura y mobiliario");var mech=Group(root,"06 Mecanismos y refugios");
        var light=Group(root,"07 Luces y ambientación");
        void Move(Component c,Transform to){if(c)c.transform.SetParent(to,true);}
        Move(camera,system);Move(controller,system);
        foreach(var c in hud)Move(c,system);
        foreach(var b in backgrounds)Move(b,sky);
        foreach(var g in globals)Move(g,light);
        Move(player,actors);Move(contact,actors);Move(exit,actors);
        foreach(var s in targets)Move(s,actors);
        foreach(var e in enemies)Move(e,actors);
        if(historicGate)Move(historicGate.transform,mech);
        if(historicCache)Move(historicCache,mech);
        foreach(var old in roots)if(old&&old.transform.parent==null)old.SetActive(false);

        PlaceActor(player.transform,p.Start,p.Ground(p.Start));
        PlaceActor(contact,p.Contact,p.Ground(p.Contact));
        if(exit)exit.position=new Vector3(p.Exit,p.Ground(p.Exit)+.25f);
        else
        {
            // Explicit serialized references are kept above. Mercado locates its train by this point instead of a fixed X.
            var t=Group(actors,"V65 · Regreso a Fénix");t.position=new Vector3(p.Exit,p.Ground(p.Exit));
            references=new SerializedObject(controller);references.FindProperty("trainExit").objectReferenceValue=t;references.ApplyModifiedPropertiesWithoutUndo();
        }
        player.gameObject.layer=LayerMask.NameToLayer("LR Actor");
        foreach(var c in player.GetComponentsInChildren<Collider2D>(true)){c.gameObject.layer=player.gameObject.layer;c.sharedMaterial=slide;}
        if(player.TryGetComponent<LastRailV6.Combat.ExpeditionRangedAttack>(out var attack))
        {
            var config=new SerializedObject(attack);
            var gun=Load<Sprite>("Assets/Art/Catalog/Frames/Weapons/pistol_9mm.png");var shotgun=Load<Sprite>("Assets/Art/Catalog/Frames/Weapons/double_shotgun.png");
            config.FindProperty("pistolArt").objectReferenceValue=gun;config.FindProperty("shotgunArt").objectReferenceValue=shotgun;
            config.FindProperty("hitLayers").intValue=LayerMask.GetMask("LR Solid","LR Enemy","LR Platform","LR Interaction","Default");
            config.ApplyModifiedPropertiesWithoutUndo();
        }
        for(int j=0;j<targets.Length;j++)
        {
            targets[j].transform.position=new Vector3(p.Supplies[j],p.Ground(p.Supplies[j])+.19f);
            targets[j].gameObject.layer=LayerMask.NameToLayer("LR Interaction");
        }
        for(int j=0;j<enemies.Length;j++)
        {
            if(j>=p.Enemies.Length){enemies[j].gameObject.SetActive(false);continue;}
            PlaceActor(enemies[j].transform,p.Enemies[j],p.Ground(p.Enemies[j]));
            foreach(var c in enemies[j].GetComponentsInChildren<Collider2D>(true)){c.gameObject.layer=LayerMask.NameToLayer("LR Enemy");c.sharedMaterial=slide;}
            var data=new SerializedObject(enemies[j]);data.FindProperty("archetype").enumValueIndex=(i==4&&j==enemies.Length-1)?3:j%3;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        MakeGround(path,p);
        switch(i)
        {
            case 0: Market();break;
            case 1: Wheat();break;
            case 2: Hardware();break;
            case 3: Central();break;
            case 4: Genesis();break;
        }
        Cover(architecture,"Retén de cobertura",p.Enemies[0]-2,p.Ground(p.Enemies[0]-2),.72f,.68f);
        var route=root.gameObject.AddComponent<V65Route>();
        route.Station=i+1;route.VisitTargets=targets.Select(x=>x.transform).ToArray();route.Contact=contact;route.Exit=exit?exit:mech;
        foreach(var b in backgrounds)
        {
            var renderer=b.GetComponent<SpriteRenderer>();
            var item=new SerializedObject(b);var cover=item.FindProperty("coverViewport");
            if(cover.boolValue && renderer)renderer.sharedMaterial=Load<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
        }
        if(!camera.TryGetComponent<CameraFollow>(out var follow))throw new InvalidOperationException("Falta CameraFollow");
        follow.Target=player.transform;follow.MinX=p.Left;follow.MaxX=p.Right;follow.LevelLeft=p.Left;follow.LevelRight=p.Right;
        follow.CenterY=p.Ground(p.Start)+1.35f;follow.FarBackground=null;follow.trackElevation=true;follow.lookAhead=.85f;
        camera.orthographicSize=4.85f;camera.transform.position=new Vector3(p.Start,p.Ground(p.Start)+1.35f,-10f);
        RemasteredVisuals.EnsureAmbient(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("No se guardó "+scene.name);
        Debug.Log($"V65 RECORRIDO {scene.name}: {p.Right-p.Left}u; misiones {string.Join(",",p.Supplies)}; GUID conservado");

        void Art(string file,float x,float width,int order=0,float lift=0,Color? color=null)=>Stamp(architecture,file,x,p.Ground(x)+lift,width,order,color??Color.white);
        void Lam(string file,float x,Color color,float radius=3f){Art(file,x,.82f,10);LocalLight(light,x,p.Ground(x)+1.55f,color,radius);}
        void Secret(float x,float elevation)
        {
            var box=Stamp(mech,Props(p,"crate_closed"),x,p.Ground(x)+elevation,.7f,16,Color.white);
            Mechanism(box,V3Mechanism.MechanismKind.SupplyCrate,"Registrar escondite",null,Load<Sprite>(Props(p,"crate_open")));
            var mask=Stamp(mech,Props(p,"locker_closed"),x,p.Ground(x)+elevation,1.13f,22,new Color(.75f,.70f,.65f));
            mask.sortingLayerName="PropsFront";
            var facade=mask.gameObject.AddComponent<V6RoomFacade>();var state=new SerializedObject(facade);
            state.FindProperty("size").vector2Value=new Vector2(2.2f,2.9f)/mask.transform.localScale.x;
            state.FindProperty("center").vector2Value=new Vector2(0,.45f)/mask.transform.localScale.x;
            state.ApplyModifiedPropertiesWithoutUndo();
        }
        void Market()
        {
            Art(A+"Mercado/galeria_arcos.png",-8,10,-1);Art(A+"Mercado/puesto_tela.png",2,3,4);
            Art(A+"Mercado/arco_comercio.png",10,4.7f,1);Art(A+"Mercado/fachada_persiana.png",13,3.5f,1);
            Interior(p,architecture,15.8f,8f,3.0f,new Color(.67f,.56f,.49f),"medical_cabinet","shelf");
            Art(A+"Mercado/galeria_madera.png",31,9f,1);Art(A+"Mercado/balcon.png",33,3,3,2.2f);
            Art(A+"Mercado/callejon.png",40,6f,0);Art(A+"Mercado/tienda_toldo.png",47,7f,1);
            Interior(p,architecture,55,9f,2.7f,new Color(.54f,.47f,.39f),"shelf","crate_closed");
            Art(A+"Mercado/cajas.png",53,1.9f,9);Art(A+"Mercado/barriles.png",58,1.42f,9);
            Art(A+"Mercado/muro_hiedra.png",64,4f,0);Lam(A+"Mercado/farol.png",17,new Color(1,.75f,.42f));
            var upper=Platform(p,path,29,37,1.28f,"Balcones · ruta superior");
            Secret(35,1.28f);Sign(mech,Props(p,"document"),p,13.2f,"Farmacia · botiquín en la consulta. La pasarela conduce a las viviendas.");
            Sign(mech,Props(p,"document"),p,-12,"Andén Fénix · vuelve con Elena antes de embarcar.");
        }
        void Wheat()
        {
            Art(A+"Trigo/casa_granja.png",4,9);Art(A+"Trigo/cerca.png",10,4,2);
            for(int x=15;x<28;x+=4)Art(A+"Trigo/cultivos.png",x,2.8f,4);
            Art(A+"Trigo/espantapajaros.png",16,1.4f,5);Art(A+"Trigo/molino.png",28,6,0);
            Art(A+"Trigo/granero_alto.png",39,9);Interior(p,architecture,43,6,2.8f,new Color(.62f,.49f,.35f),"barrel","shelf");
            Art(A+"Trigo/pacas.png",40,2,5);Art(A+"Trigo/silos.png",54,10,0);Art(A+"Trigo/silo.png",59,5,1);
            Interior(p,architecture,64,7,2.7f,new Color(.53f,.44f,.33f),"crate_closed","bench");
            Art(A+"Trigo/cobertizo.png",72,6);Platform(p,path,40,47,1.25f,"Henil · viga y paso superior");
            Secret(45,1.25f);Hazard(mech,p,25.6f,1.1f);Sign(mech,Props(p,"document"),p,22.4f,"Rastrojo contaminado · cruza de un salto o espera a que se disipe.");
        }
        void Hardware()
        {
            Art(A+"Hardware/fabrica_ventanas.png",5,10);Art(A+"Hardware/fabrica_tuberias.png",18,12);
            Art(A+"Hardware/tanques.png",23,4,4);Art(A+"Hardware/Equipamiento/torno.png",19,3,5);
            Art(A+"Hardware/fabrica_dientes.png",30,9);Art(A+"Hardware/Equipamiento/grua.png",35,4,4);
            Interior(p,architecture,41,9,3.1f,new Color(.46f,.51f,.57f),"terminal_off","generator_off");
            Art(A+"Hardware/conducto_a.png",46,3,6);
            Art(A+"Hardware/fabrica_porton.png",62,9);Art(A+"Hardware/Equipamiento/cajonera.png",67,2.5f,7);
            PoweredGate(mech,p,38.5f,41.1f);Platform(p,path,48,54,1.45f,"Pasarela de mantenimiento");Secret(51,1.45f);
            Lift(mech,p,48.6f,.93f);Lam(A+"Hardware/luz.png",45,new Color(.42f,.78f,1));
        }
        void Central()
        {
            Art(A+"Central/fachada_terminal.png",4,14);Art(A+"Central/arcos.png",16,10);
            Interior(p,architecture,19,7.5f,3.1f,new Color(.48f,.52f,.56f),"desk","locker_closed");
            Art(A+"Central/Equipamiento/panel_horarios.png",22,2.2f,6);Art(A+"Central/arco_soporte.png",31,4.6f);
            for(int x=37;x<52;x+=6)Art(A+"Central/arcos.png",x,5.8f,1,0,new Color(.59f,.62f,.66f));
            Interior(p,architecture,44,15,3.35f,new Color(.27f,.30f,.34f),"terminal_off","crate_closed");
            Lam(A+"Central/Equipamiento/lampara.png",42,new Color(.53f,.75f,1),4f);
            Art(A+"Central/cubierta_recta.png",65,11,1,1.6f);Art(A+"Central/cubierta_vitral.png",77,11,1);
            Art(A+"Central/Equipamiento/maletas.png",69,1.8f,6);Platform(p,path,66,72,1.2f,"Balcón de señales");Secret(68,1.2f);
            Sign(mech,Props(p,"document"),p,63,"Corredor de facciones · el contacto te espera en la terminal para la decisión.");
        }
        void Genesis()
        {
            Interior(p,architecture,7,13,3.1f,new Color(.29f,.44f,.48f),"terminal_on","shelf");
            Art(A+"Genesis/Equipamiento/mesa_laboratorio.png",20,3.3f,6);
            Art(A+"Genesis/Equipamiento/capsula_horizontal.png",26,3.55f,6);
            Interior(p,architecture,38,15,3.4f,new Color(.26f,.40f,.44f),"terminal_off","locker_closed");
            Art(A+"Genesis/capsulas_grupo.png",38,7f,6);Art(A+"Genesis/Equipamiento/servidores_equipo.png",49,4,6);
            Art(A+"Genesis/Equipamiento/terminal.png",52,2.4f,8);
            LocalLight(light,39,p.Ground(39)+1.7f,new Color(.25f,1,.73f),5.3f);
            if(historicGate)
            {
                historicGate.transform.position=new Vector3(42.7f,p.Ground(42.7f)+.90f);
                historicGate.layer=LayerMask.NameToLayer("LR Interaction");
                // Gate remains the original reversible mechanism; QA and player can open from either side.
            }
            if(historicCache){historicCache.transform.position=new Vector3(44.4f,p.Ground(44.4f)+.18f);historicCache.name="Alijo histórico · Cuarentena";}
            Sign(mech,Props(p,"document"),p,40.25f,"Cuarentena · abre la compuerta manualmente: el alijo histórico está al otro lado. La rampa regresa al laboratorio.");
            Interior(p,architecture,71,13,3.35f,new Color(.31f,.53f,.58f),"terminal_on","locker_closed");
            Art(A+"Genesis/Equipamiento/arco_seguridad.png",80,5,5);Art(A+"Genesis/Equipamiento/capsula_horizontal.png",86,5,5);
            LocalLight(light,86,p.Ground(86)+2.1f,new Color(.38f,.94f,1),5f);
            Platform(p,path,70,75,1.27f,"Balda de contingencia superior");Secret(73,1.27f);
            Hazard(mech,p,59f,1.2f);
        }
    }

    private static void MakeGround(Transform root,Plan p)
    {
        var terrain="Assets/LastRailTerrain/"+p.Terrain+"/";
        var top=new[]{Load<Sprite>(terrain+"suelo_superior_centro.png"),Load<Sprite>(terrain+"suelo_superior_centro_textura_v01.png"),Load<Sprite>(terrain+"suelo_superior_centro_textura_v02.png")};
        var fill=Load<Sprite>(terrain+"relleno_centro.png");
        var up=Load<Sprite>(terrain+"rampa_sube_derecha.png");var down=Load<Sprite>(terrain+"rampa_sube_izquierda.png");
        // One collision edge for the entire road, with guard rails and hand-authored elevation knots.
        var edge=Group(root,"LR Solid · borde continuo").gameObject.AddComponent<EdgeCollider2D>();edge.gameObject.layer=solidLayer;edge.sharedMaterial=slide;
        edge.points=p.Grade.Select(v=>new Vector2(v.x,v.y+BaseY)).ToArray();
        foreach(float x in new[]{p.Left+.1f,p.Right-.1f}) Box(root,"Límite de mapa",x,p.Ground(x)+5,.2f,10,solidLayer);
        for(int x=p.Left;x<p.Right;x++)
        {
            float a=p.Ground(x),b=p.Ground(x+1), low=Mathf.Min(a,b), dy=Mathf.Abs(b-a);
            if(dy>.005f)
                Paint(root,"Rampa", b>a?up:down,new Vector2(x+.5f,low+dy*.5f),new Vector2(1,dy),"Street",1,Color.white);
            Paint(root,"Borde de solera",top[(Math.Abs(x*17)%9)<2?Math.Abs(x)%3:0],new Vector2(x+.5f,low-.5f),Vector2.one,"Street",0,Color.white);
            for(int y=1;y<=5;y++)Paint(root,"Relleno",fill,new Vector2(x+.5f,low-.5f-y),Vector2.one,"Street",-1,new Color(.77f,.74f,.72f));
        }
        if(p.Theme=="mercado"||p.Theme=="central")
        {
            var track=Load<Sprite>(A+(p.Theme=="mercado"?"Mercado":"Central")+"/Vias/via_recta.png");
            for(int x=p.Theme=="mercado"?p.Left:74;x<(p.Theme=="mercado"?1:p.Right);x++)Paint(root,"Traviesa",track,new Vector2(x+.5f,p.Ground(x)-.24f),new Vector2(1,.36f),"Street",3,Color.white);
        }
    }

    private static void Interior(Plan p,Transform root,float x,float width,float height,Color tint,string furniture,string extra)
    {
        float y=p.Ground(x);var tile="Assets/LastRailV6/ProductionKit/Sprites/Tiles/"+p.Theme+"_64/";
        string theme=p.Theme switch{"mercado"=>"Mercado","trigo"=>"Trigo","hardware"=>"Hardware","central"=>"Central",_=>"Genesis"};
        var group=Group(root,"Corte transitable · "+x);
        for(int col=0;col<(int)width;col++) for(int row=0;row<Mathf.CeilToInt(height);row++)
        {
            var wall=AssetDatabase.LoadAssetAtPath<Sprite>(A+theme+"/Muros/muro_variante_"+(col%4==row?1:0)+".png");
            if(!wall)wall=Load<Sprite>(tile+"wall_plain.png");
            Paint(group,"Muro interior",wall,new Vector2(x-width*.5f+col+.5f,y+row+.5f),Vector2.one,"Buildings",2,tint);
        }
        var roof=Load<Sprite>(tile+"roof.png");
        for(int col=0;col<(int)width;col++)Paint(group,"Dintel y cubierta",roof,new Vector2(x-width*.5f+col+.5f,y+height),Vector2.one,"Buildings",6,Color.white);
        Stamp(group,Props(p,furniture),x-1.35f,y,1.26f,7,Color.white);Stamp(group,Props(p,extra),x+1.54f,y,1.1f,7,Color.white);
        Stamp(group,Props(p,"lamp_on"),x+.25f,y,.64f,7,Color.white);
    }
    private static Collider2D Platform(Plan p,Transform parent,int x1,int x2,float elevation,string name)
    {
        float y=p.Ground((x1+x2)*.5f)+elevation;var sprite=Load<Sprite>("Assets/LastRailTerrain/"+p.Terrain+"/plataforma_centro.png");
        for(int x=x1;x<x2;x++)Paint(parent,"Forjado",sprite,new Vector2(x+.5f,y-.5f),Vector2.one,"Buildings",5,Color.white);
        var body=Box(parent,name,(x1+x2)*.5f,y-.1f,x2-x1,.2f,platformLayer);
        body.gameObject.AddComponent<V3Surface>();return body;
    }
    private static void Lift(Transform parent,Plan p,float x,float height)
    {
        var sprite=Load<Sprite>("Assets/LastRailTerrain/"+p.Terrain+"/plataforma_centro.png");
        var art=Paint(parent,"Elevador auxiliar",sprite,new Vector2(x,p.Ground(x)+.58f),new Vector2(1.25f,.36f),"Buildings",9,Color.white);
        var box=art.gameObject.AddComponent<BoxCollider2D>();box.size=new Vector2(sprite.bounds.size.x,.25f);
        art.gameObject.layer=platformLayer;art.gameObject.AddComponent<V3Surface>();
        var m=Mechanism(art,V3Mechanism.MechanismKind.Lift,null,box);var s=new SerializedObject(m);
        s.FindProperty("travel").floatValue=height;s.FindProperty("period").floatValue=3.6f;s.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void PoweredGate(Transform parent,Plan p,float sx,float gx)
    {
        var render=Stamp(parent,Props(p,"door_closed"),gx,p.Ground(gx),1,14,Color.white);
        render.gameObject.layer=LayerMask.NameToLayer("LR Interaction");
        var collider=render.gameObject.AddComponent<BoxCollider2D>();collider.size=new Vector2(.28f,1.85f);collider.offset=new Vector2(0,.93f);
        var door=Mechanism(render,V3Mechanism.MechanismKind.Gate,null,collider,Load<Sprite>(Props(p,"door_open")));
        var panel=Stamp(parent,Props(p,"terminal_off"),sx,p.Ground(sx)+.35f,.8f,15,Color.white);
        panel.name="V65 · Relé de bombas";
        var sw=Mechanism(panel,V3Mechanism.MechanismKind.Generator,"Energizar circuito de bombas",null,Load<Sprite>(Props(p,"terminal_on")));
        var so=new SerializedObject(sw);so.FindProperty("linked").objectReferenceValue=door;so.ApplyModifiedPropertiesWithoutUndo();
        Sign(parent,Props(p,"document"),p,sx-2.6f,"Tablero de bombas: restablecer corriente para abrir la compuerta de paso.");
    }
    private static void Hazard(Transform parent,Plan p,float x,float span)
    {
        var art=Stamp(parent,Props(p,"generator_off"),x,p.Ground(x),span,9,new Color(.73f,1,.59f));
        art.name="V65 · Peligro intermitente";art.gameObject.layer=LayerMask.NameToLayer("LR Hazard");
        var c=art.gameObject.AddComponent<BoxCollider2D>();c.isTrigger=true;c.size=new Vector2(.92f,.50f);c.offset=new Vector2(0,.25f);
        Mechanism(art,V3Mechanism.MechanismKind.Spores,null,c,Load<Sprite>(Props(p,"generator_on")));
    }
    private static void Cover(Transform parent,string name,float x,float y,float w,float h)
    {
        var t=Stamp(parent,A+"Mercado/cajas.png",x,y,w,8,Color.white);t.name=name;
        var body=t.gameObject.AddComponent<BoxCollider2D>();body.size=new Vector2(w,h)/t.transform.localScale.x;body.offset=new Vector2(0,h*.5f)/t.transform.localScale.x;
        t.gameObject.layer=solidLayer;body.sharedMaterial=slide;
    }
    private static void Sign(Transform parent,string icon,Plan p,float x,string message)
    {
        var art=Stamp(parent,icon,x,p.Ground(x)+.43f,.52f,12,Color.white);
        var note=Mechanism(art,V3Mechanism.MechanismKind.Document,"Leer cartel",null);
        var so=new SerializedObject(note);so.FindProperty("interactionText").stringValue=message;so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static V3Mechanism Mechanism(SpriteRenderer art,V3Mechanism.MechanismKind kind,string label,Collider2D c,Sprite alternate=null)
    {
        var m=art.gameObject.AddComponent<V3Mechanism>();var s=new SerializedObject(m);
        s.FindProperty("kind").enumValueIndex=(int)kind;s.FindProperty("visual").objectReferenceValue=art;s.FindProperty("solid").objectReferenceValue=c;
        s.FindProperty("alternate").objectReferenceValue=alternate;s.FindProperty("contextualLabel").stringValue=label??"";
        s.FindProperty("range").floatValue=1.65f;s.ApplyModifiedPropertiesWithoutUndo();return m;
    }
    private static void LocalLight(Transform parent,float x,float y,Color color,float radius)
    {
        var t=Group(parent,"Luz local");t.position=new Vector3(x,y);var l=t.gameObject.AddComponent<Light2D>();l.lightType=Light2D.LightType.Point;
        l.color=color;l.intensity=.40f;l.pointLightOuterRadius=radius;l.pointLightInnerRadius=.7f;
        var props=new SerializedObject(l);var layers=props.FindProperty("m_ApplyToSortingLayers");layers.arraySize=2;
        layers.GetArrayElementAtIndex(0).intValue=SortingLayer.NameToID("Buildings");layers.GetArrayElementAtIndex(1).intValue=SortingLayer.NameToID("Characters");props.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void PlaceActor(Transform t,float x,float ground)
    {
        var collider=t.GetComponent<Collider2D>();
        var art=t.GetComponentInChildren<SpriteRenderer>();
        float bottom=collider?collider.bounds.min.y:art?art.bounds.min.y:t.position.y;
        t.position=new Vector3(x,ground+.055f+(t.position.y-bottom),0);
    }
    private static BoxCollider2D Box(Transform parent,string name,float x,float y,float w,float h,int layer)
    {var t=Group(parent,name);t.position=new Vector3(x,y);t.gameObject.layer=layer;var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(w,h);c.sharedMaterial=slide;return c;}
    private static SpriteRenderer Stamp(Transform root,string file,float x,float y,float width,int order,Color tint)
    {
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(file);
        if(!sprite){Debug.LogWarning("Arte V65 omitido: "+file);sprite=Load<Sprite>(K+"mercado_props/document.png");}
        float k=width/sprite.bounds.size.x;
        return Paint(root,System.IO.Path.GetFileNameWithoutExtension(file),sprite,new Vector2(x,y-sprite.bounds.min.y*k),sprite.bounds.size*k,"Buildings",order,tint);
    }
    private static SpriteRenderer Paint(Transform root,string name,Sprite sprite,Vector2 point,Vector2 size,string layer,int order,Color tint)
    {
        var t=Group(root,name);t.position=point;t.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);t.gameObject.layer=propLayer;
        var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=lit;r.sortingLayerName=layer;r.sortingOrder=order;r.color=tint;return r;
    }
    private static string Props(Plan p,string key)=>K+p.Theme+"_props/"+key+".png";
    private static Transform Group(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    private static T Load<T>(string path)where T:UnityEngine.Object{var a=AssetDatabase.LoadAssetAtPath<T>(path);return a?a:throw new InvalidOperationException("Falta "+path);}
}
