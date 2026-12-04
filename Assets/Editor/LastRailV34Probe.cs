using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Obj=UnityEngine.Object;

[InitializeOnLoad] public static class LastRailV34Probe {
    const string KeyQA="LAST_RAIL_V34_QA";
    static bool ArtPass=>Environment.GetCommandLineArgs().Contains("-lrV7");
    static bool Rebuild=>ArtPass||Environment.GetCommandLineArgs().Contains("-lrV65");
    static string Dir=>ArtPass?"Documentacion_V7/QA/":Rebuild?"Documentacion_V65/QA/":Environment.GetCommandLineArgs().Contains("-lrV6")?"Documentacion_V6/Campana/":Environment.GetCommandLineArgs().Contains("-lr35Regression")?"Verificacion_V35/Regresion/":"Verificacion_V34/";
    static bool Survival=>Environment.GetCommandLineArgs().Contains("-v6Survival");
    static string mode,scene,log; static int choice,frame,stage=-1,qty=-1,shot,attempt,room,phase;
    static float since,mark,lastMove,health=100,lastEffect;static Keyboard kb;static KeyboardState cmd;
    static Transform[] rooms;static float from,cacheX;static int dir,failures,mechanic;static bool retrySeen;static float liftMin,liftMax,rideMin,rideMax;
    static LastRailV34Probe(){EditorApplication.update+=Tick;}
    static string Arg(string k,string fallback){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,k);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
    public static void Run(){if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-lr34QA"))throw new Exception("Batch QA only");mode=Arg("-lrMode","campaign");choice=int.Parse(Arg("-lrChoice","1"));log=Dir+mode+choice+".tsv";Directory.CreateDirectory(Dir);File.WriteAllText(log,"scene\tevent\n");if(mode=="seed")PlayerPrefs.DeleteKey(KeyQA);if(mode=="branch"){var checkpoint=File.ReadAllText(Dir+"genesis.checkpoint");if(Environment.GetCommandLineArgs().Contains("-v6EndingFixture")){checkpoint=System.Text.RegularExpressions.Regex.Replace(checkpoint,"\"health\"\\s*:\\s*[0-9.]+","\"health\":100");Note("fixture de finales: salud inicial 100; resto del checkpoint de campaña sin cambios");}PlayerPrefs.SetString(KeyQA,checkpoint);PlayerPrefs.Save();}EditorSceneManager.OpenScene("Assets/Scenes/"+(mode=="train"?LastRailCampaign.TrainScene:mode=="routes"||mode=="cover"?LastRailCampaign.Scenes[0]:mode=="quarantine"?LastRailCampaign.Scenes[4]:LastRailCampaign.MenuScene)+".unity");SessionState.SetBool("LR34",true);EditorApplication.EnterPlaymode();}
    static T F<T>(object o,string k)=>(T)o.GetType().GetField(k,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
    static void Note(string msg)=>File.AppendAllText(log,scene+"\t"+msg+"\n");
    static void End(int code){Note("exit="+code);SessionState.SetBool("LR34",false);EditorApplication.Exit(code);}
    static bool Pulse(float p)=>Time.time%p<p*.48f;
    static void Feed(){if(InputState.currentUpdateType==InputUpdateType.Dynamic && kb!=null){kb.MakeCurrent();InputSystem.QueueStateEvent(kb,cmd);}}
    static void Tick(){if(!SessionState.GetBool("LR34",false)||!Application.isPlaying||Time.frameCount==frame)return;frame=Time.frameCount;try{Step();}catch(Exception e){Note(e.ToString());End(9);}}
    static void Step(){if(kb==null){mode=Arg("-lrMode","campaign");choice=int.Parse(Arg("-lrChoice","1"));log=Dir+mode+choice+".tsv";kb=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.onBeforeUpdate+=Feed;}
        cmd=new KeyboardState();string n=SceneManager.GetActiveScene().name;if(n!=scene){scene=n;stage=qty=-1;since=lastMove=Time.time;shot=0;health=LastRailCampaign.Health;rooms=null;room=phase=0;Note("load; hp="+health+" fuel="+LastRailCampaign.Fuel);}Time.timeScale=3;
        float elapsed=Time.time-since;if(elapsed<.45f)return;
        if(mode=="train"){TrainWalk(elapsed);return;}
        if(scene==LastRailCampaign.MenuScene){if(shot==0){Capture("Menu",1280,720);shot++;}cmd.Set(mode=="seed"?Key.Enter:Key.C,Pulse(.42f));if(elapsed>8)End(2);return;}
        if(mode=="seed"){Note("new game saved="+LastRailCampaign.HasSave);End(LastRailCampaign.HasSave?0:2);return;}
        if(mode=="market"&&scene==LastRailCampaign.TrainScene){Note("Mercado completo y llegada a Fénix");End(0);return;}
        if(scene==LastRailCampaign.TrainScene){if(shot==0){Capture("Fenix",1280,720);shot++;}if(elapsed<2)cmd.Set(Key.Digit1,Pulse(.45f));else if(elapsed<3.5f)cmd.Set(Key.Digit2,Pulse(.45f));else if(elapsed<4.5f)cmd.Set(Key.Digit3,Pulse(.4f));else cmd.Set(Key.Enter,Pulse(.4f));if(elapsed>15)End(3);return;}
        var p=Obj.FindFirstObjectByType<PlayerController>();if(!p)return;if(mode=="routes"){Route(p);return;}
        if(mode=="cover"){CoverTest(p,elapsed);return;}
        if(mode=="quarantine"){Quarantine(p,elapsed);return;}
        if(mode=="retry"){
            if(phase==0){mark=p.transform.position.x;p.GetComponent<Rigidbody2D>().position=new Vector2(mark,-14);phase++;return;}
            if(!p.ControlEnabled){if(phase==1){Note("defeat after staged fall; pressing R");phase++;}cmd.Set(Key.R,Pulse(.4f));}
            else if(phase==2){bool reset=Mathf.Abs(p.transform.position.x-mark)<.6f&&p.transform.position.y>-12;Note($"restart x={p.transform.position.x:F2} y={p.transform.position.y:F2} control={p.ControlEnabled}");End(reset?0:8);}
            if(elapsed>10)End(8);return;}
        int i=Array.IndexOf(LastRailCampaign.Scenes,scene);object c=i==0?(object)Obj.FindFirstObjectByType<LastRailPrototype>():Obj.FindFirstObjectByType<CampaignStation>();if(c==null)return;
        if(i==4&&mode=="campaign"&&shot==0&&LastRailCampaign.HasSave)File.WriteAllText(Dir+"genesis.checkpoint",PlayerPrefs.GetString(KeyQA));
        float x=p.transform.position.x;float hp=F<float>(c,"health");int st=F<int>(c,i==0?"missionStage":"stage"),q=F<int>(c,i==0?"collectedSupplies":"collected");if(st!=stage||q!=qty){stage=st;qty=q;Note($"x={x:F2} stage={st} items={q} hp={hp}");lastMove=Time.time;}
        if(hp<health){var near=Obj.FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Where(e=>!e.IsDefeated).OrderBy(e=>Vector2.Distance(e.transform.position,p.transform.position)).FirstOrDefault();Note($"damage x={x:F2} y={p.transform.position.y:F2} hp={hp} nearest={near?.name} dist={(near?Vector2.Distance(near.transform.position,p.transform.position):-1):F2}");}health=hp;
        if(LastRailCampaign.Ending!=0){Note("ending="+LastRailCampaign.Ending);End(LastRailCampaign.Ending==choice?0:7);return;}
        if(!p.ControlEnabled){if(!retrySeen){Note("defeat");retrySeen=true;attempt++;}cmd.Set(Key.R,Pulse(.4f));if(attempt>2)End(4);return;}retrySeen=false;
        Transform goal=F<Transform>(c,i==0?"npc":"contact");if(st==1){var item=Obj.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Where(a=>a.isActiveAndEnabled&&!a.Collected).OrderBy(a=>Mathf.Abs(a.transform.position.x-x)).FirstOrDefault();if(item)goal=item.transform;}if(st==3&&i!=0)goal=F<Transform>(c,"exit");var marketExit=st==3&&i==0&&Rebuild?F<Transform>(c,"trainExit"):null;
        float tx=marketExit?marketExit.position.x:st==3&&i==0?-10.4f:goal.position.x;
        float delta=tx-x;if(Mathf.Abs(x-mark)>.2f){mark=x;lastMove=Time.time;}if(Mathf.Abs(delta)>.13f)cmd.Set(delta>0?Key.D:Key.A,true);cmd.Set(Key.F,Pulse(.38f));
        // V6 keeps optional room thresholds on the street. A mission-only run deliberately interacts near its actual target.
        bool atQuarantineGate=i==4 && Mathf.Abs(x-67.25f)<.8f && Mathf.Abs(p.transform.position.y+1.95f)<.65f && Time.time-lastMove>.5f &&
            GameObject.Find("Compuerta de acceso opcional")?.GetComponent<Collider2D>()?.enabled == true;
        bool takeAid=Survival&&hp<85&&i>0&&(F<string>(c,"prompt")??"").Contains("+10 salud");
        if(Rebuild)
        {
            bool hasGateAhead = i==2 && st==1 && x<42f && tx>41f && GameObject.Find("V65 · Relé de bombas")?.GetComponent<V3Mechanism>()?.CanUse==true;
            bool gateside = i==4 && Mathf.Abs(x-42.7f)<1.12f && Time.time-lastMove>.35f && GameObject.Find("Compuerta de acceso opcional")?.GetComponent<Collider2D>()?.enabled == true;
            bool aid=hp<82&&i>0&&((F<string>(c,"prompt")??"").Contains("Recoger auxilio")||(F<string>(c,"prompt")??"").Contains("escondite"));
            cmd.Set(Key.E,(Mathf.Abs(delta)<1.15f||hasGateAhead||gateside||aid)&&Pulse(.34f));
        }
        else cmd.Set(Key.E,(!Environment.GetCommandLineArgs().Contains("-lrV6")||Mathf.Abs(delta)<1.15f||atQuarantineGate||takeAid)&&Pulse(.34f));
        if(Survival)
        {
            var aim=(Vector2)p.transform.position+Vector2.up*.5f;
            var hit=Physics2D.LinecastAll(aim,aim+p.FacingDirection*5f)
                .FirstOrDefault(h=>h.collider&&!h.collider.isTrigger&&!h.collider.transform.IsChildOf(p.transform));
            if(hit.collider&&hit.collider.GetComponentInParent<EnemyController>() is EnemyController enemy&&!enemy.IsDefeated)cmd.Set(Key.J,Pulse(.48f));
            else cmd.Set(Key.K,Pulse(.7f));
        }
        cmd.Set(i==4&&st==3?(choice==3?Key.Digit3:choice==2?Key.Digit2:Key.Digit1):Key.Digit1,Pulse(.39f));if(Time.time-lastMove>.26f)cmd.Set(Key.Space,Pulse(.79f));
        if(Rebuild && st==1 && shot<4)
        {
            var route=Obj.FindFirstObjectByType<V65Route>();
            if(route){float[] checkpoints={route.VisitTargets[0].position.x-6f,route.VisitTargets[0].position.x-1f,route.VisitTargets[1].position.x-1f,route.VisitTargets[2].position.x-1f};if(x>checkpoints[shot]){Capture(scene+"-"+shot,1920,1080);shot++;}}
        }
        else if(!Rebuild&&x>20+shot*48){Capture(scene+"-"+shot,960,540);shot++;}
        if(Time.time-lastMove>15||elapsed>650){Note($"stalled {p.transform.position:F2} target={goal.name}, x={tx:F2}");End(5);}}
    static void Route(PlayerController p){if(rooms==null){rooms=Obj.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Interior ·")).OrderBy(t=>t.position.x).ToArray();if(rooms.Length!=7)throw new Exception("room count");}
        if(room>=7){if(!Mechanics(p))return;mechanic=0;int i=Array.IndexOf(LastRailCampaign.Scenes,scene);if(i==4){End(failures==0?0:6);return;}SceneManager.LoadScene(LastRailCampaign.Scenes[i+1]);return;}
        var r=rooms[room];var cache=r.Find("Auxilio de exploración [E]");var stair=r.Find("Escalera de acceso");var body=p.GetComponent<Rigidbody2D>();if(phase==0){dir=stair&&stair.gameObject.activeSelf?(stair.position.x<r.position.x?1:-1):1;float span=stair&&stair.gameObject.activeSelf?Mathf.Abs(stair.position.x-r.position.x)+stair.GetComponent<SpriteRenderer>().bounds.extents.x:3;from=r.position.x-dir*(span+.55f);cacheX=cache.position.x;body.position=new Vector2(from,r.position.y+.35f);body.linearVelocity=Vector2.zero;phase=1;lastEffect=Time.time;return;}
        bool used=F<bool>(cache.GetComponent<V3Mechanism>(),"activated");float x=body.position.x;float dx=(phase==1?cacheX:from)-x;cmd.Set(Key.E,Pulse(.32f));cmd.Set(Key.F,Pulse(.38f));if(Mathf.Abs(dx)>.13f)cmd.Set(dx>0?Key.D:Key.A,true);if(!used&&Time.time-lastEffect>2)cmd.Set(Key.Space,Pulse(.87f));if(phase==1&&used){Note($"sector={room+1} reached x={x:F2} y={body.position.y:F2}");phase=2;lastEffect=Time.time;if(room==1||room==4)Capture(scene+"-ruta"+room,room==1?800:1260,room==1?600:540);}
        Camera.main.aspect=room==1?4f/3:room==4?21f/9:16f/9;
        if(Mathf.Abs(x-mark)>.16f){mark=x;lastMove=Time.time;}if(phase==2&&Time.time-lastMove>.32f&&Mathf.Abs(dx)>.3f)cmd.Set(Key.Space,Pulse(.78f));
        if(phase==2&&Mathf.Abs(dx)<.3f&&p.IsGrounded||Time.time-lastEffect>10||!p.ControlEnabled){bool ok=phase==2&&Mathf.Abs(dx)<.3f&&p.IsGrounded;if(!ok)failures++;Note($"sector={room+1} cache={used} return={ok} hpControl={p.ControlEnabled} x={x:F2} target={from:F2}");room++;phase=0;}}
    static void TrainWalk(float elapsed)
    {
        if(scene==LastRailCampaign.Scenes[1]){bool ok=LastRailCampaign.Station==2&&Mathf.Abs(LastRailCampaign.Fuel-56f)<.01f;Note("llegada por cabina; combustible="+LastRailCampaign.Fuel);End(ok?0:10);return;}
        if(elapsed>25f){Note("tren agotó tiempo, fase="+phase);End(10);return;}
        var train=Obj.FindFirstObjectByType<TrainJourney>();if(!train)return;
        if(F<bool>(train,"moving")){if(phase!=4){Note("cabina E; vista exterior="+(Camera.main.transform.position.x<100f));if(Camera.main.transform.position.x>=100f){End(10);return;}phase=4;}return;}
        var inside=Obj.FindFirstObjectByType<TrainInterior>();if(!inside)return;
        if(phase==0)
        {
            if(inside.Resting){phase=1;lastEffect=Time.time;Note("E permite descansar");}
            else cmd.Set(Key.E,Pulse(.5f));
            return;
        }
        if(phase==1)
        {
            if(Time.time-lastEffect<.20f)return;
            if(inside.Resting)cmd.Set(Key.E,Pulse(.5f));
            else {phase=2;Note("E permite levantarse");}
            return;
        }
        if(inside.Nearby()?.Kind==TrainInterior.Action.Depart)
        {
            if(phase==2){phase=3;Note("D hasta la cabina por el pasillo");Capture("Fenix_Cabina",1280,720);}
            cmd.Set(Key.E,Pulse(.5f));
        }
        else cmd.Set(Key.D,true);
    }
    static void Quarantine(PlayerController p,float elapsed)
    {
        if(elapsed>52||!p.ControlEnabled){Note($"No se completó Cuarentena; fase={phase}, posición={p.transform.position:F2}");End(11);return;}
        var gate=GameObject.Find("Compuerta de acceso opcional").GetComponent<Collider2D>();
        var cache=GameObject.Find("Alijo histórico · Cuarentena").GetComponent<V3Mechanism>();
        var x=p.transform.position.x;
        cmd.Set(Key.F,Pulse(.36f));
        var front=Physics2D.LinecastAll((Vector2)p.transform.position+Vector2.up*.47f,(Vector2)p.transform.position+Vector2.up*.47f+p.FacingDirection*4f)
            .FirstOrDefault(h=>h.collider&&!h.collider.isTrigger&&!h.collider.transform.IsChildOf(p.transform));
        if(front.collider&&front.collider.name=="Retén de cobertura"&&front.distance<1.23f)cmd.Set(Key.Space,Pulse(.68f));
        if(front.collider&&front.collider.GetComponentInParent<EnemyController>() is EnemyController enemy&&!enemy.IsDefeated)cmd.Set(Key.J,Pulse(.49f));
        else cmd.Set(Key.K,Pulse(.73f));
        if(phase==0)
        {
            cmd.Set(Key.D,true);
            if(x>gate.bounds.center.x-.95f){phase=1;Note("llegada física ante compuerta");}
        }
        else if(phase==1)
        {
            if(gate.enabled)cmd.Set(Key.E,Pulse(.36f));
            else {phase=2;Note("compuerta abierta mediante E");}
        }
        else if(phase==2)
        {
            float delta=cache.transform.position.x-x;
            if(delta>.49f)cmd.Set(Key.D,true);
            else cmd.Set(Key.E,Pulse(.36f));
            if(F<bool>(cache,"activated")){phase=3;Note("alijo histórico registrado");Capture("Gen_Cuarentena",1920,1080);}
        }
        else
        {
            cmd.Set(Key.A,true);
            if(x<21&&p.IsGrounded){Note("retorno físico de Cuarentena al laboratorio");End(0);}
        }
    }
    static void CoverTest(PlayerController p,float elapsed)
    {
        var combat=p.GetComponent<LastRailV6.Combat.ExpeditionRangedAttack>();
        if(elapsed>35f||!p.ControlEnabled){Note($"Prueba de cobertura/impacto incompleta fase={phase} posición={p.transform.position:F2}");End(12);return;}
        var face=(Vector2)p.FacingDirection;
        // QA-only wall next to the spawn, removed between shots; no actor is relocated.
        if(phase==0)
        {
            var wall=new GameObject("QA · cobertura cerrada");wall.transform.position=p.transform.position+Vector3.right*1.15f+Vector3.up*.65f;
            wall.layer=LayerMask.NameToLayer("LR Solid");wall.AddComponent<BoxCollider2D>().size=new Vector2(.25f,2f);
            phase=1;lastEffect=Time.time;
        }
        if(phase==1)
        {
            if(face.x<0){cmd.Set(Key.D,true);return;}
            if(Time.time-lastEffect<.2f)return;
            cmd.Set(Key.J,Pulse(.55f));
            if(F<string>(combat,"feedback")=="Disparo bloqueado")
            {
                Note("Pistola derecha: colisión detiene el raycast");
                Obj.Destroy(GameObject.Find("QA · cobertura cerrada"));phase=2;lastEffect=Time.time;
            }
            return;
        }
        if(phase==2)
        {
            if(Time.time-lastEffect<.4f)return;
            cmd.Set(Key.J,Pulse(.55f));
            if(F<string>(combat,"feedback")=="Sin impacto") {Note("Sin cobertura: el disparo sale y gasta una bala");phase=3;lastEffect=Time.time;}
            return;
        }
        if(phase==3)
        {
            int ammo=F<int>(combat,"loaded");
            cmd.Set(Key.K,Pulse(.8f));
            if(ammo==6){Note("Se completó recarga desde la reserva");phase=4;}
            return;
        }
        float px=p.transform.position.x;
        var targetEnemy=Obj.FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Where(e=>!e.IsDefeated&&e.transform.position.x>px-.75f).OrderBy(e=>Mathf.Abs(e.transform.position.x-px)).FirstOrDefault();
        float delta=targetEnemy?targetEnemy.transform.position.x-px:6;
        if(px<23.65f||delta>3.6f)cmd.Set(Key.D,true);
        if(px>20f&&px<22.7f)cmd.Set(Key.Space,Pulse(.73f));
        if(phase==4)
        {
            if(px<22.6f || !p.IsGrounded)return;
            cmd.Set(Key.J,Pulse(.49f));
            if(F<string>(combat,"feedback")=="Impacto")
            {Note("Impacto registrado contra un EnemyController del recorrido real");Capture("Mercado_Combate",1920,1080);End(0);}
        }
    }
    static bool Mechanics(PlayerController p){var ms=Obj.FindObjectsByType<V3Mechanism>(FindObjectsSortMode.None);var body=p.GetComponent<Rigidbody2D>();var bar=ms.First(a=>a.name.StartsWith("Barricada rompible"));var hazard=ms.First(a=>a.name.StartsWith("Peligro intermitente"));var lift=ms.FirstOrDefault(a=>F<V3Mechanism.MechanismKind>(a,"kind")==V3Mechanism.MechanismKind.Lift);object c=scene==LastRailCampaign.Scenes[0]?(object)Obj.FindFirstObjectByType<LastRailPrototype>():Obj.FindFirstObjectByType<CampaignStation>();
        if(mechanic==0){body.position=(Vector2)bar.transform.position+Vector2.left*.7f;body.linearVelocity=Vector2.zero;lastEffect=Time.time;mechanic++;return false;}
        if(mechanic==1){cmd.Set(Key.F,Pulse(.41f));if(Time.time-lastEffect<2.7f)return false;bool ok=!bar.GetComponent<Collider2D>().enabled;Note("destructible_open="+ok);if(!ok)failures++;health=F<float>(c,"health");lastEffect=Time.time;mechanic++;}
        if(mechanic==2){var h=hazard.GetComponent<Collider2D>();body.position=(Vector2)h.bounds.center-Vector2.up*.25f;body.linearVelocity=Vector2.zero;if(Time.time-lastEffect<5)return false;bool ok=h.isTrigger&&F<float>(c,"health")<health;Note("hazard_trigger_damage="+ok);if(!ok)failures++;if(!lift)return true;var b=lift.GetComponent<Collider2D>().bounds;body.position=new Vector2(b.center.x,b.max.y+.06f);body.linearVelocity=Vector2.zero;lastEffect=Time.time;liftMin=rideMin=float.MaxValue;liftMax=rideMax=float.MinValue;mechanic++;return false;}
        if(Time.time-lastEffect>.4f){liftMin=Mathf.Min(liftMin,lift.transform.position.y);liftMax=Mathf.Max(liftMax,lift.transform.position.y);rideMin=Mathf.Min(rideMin,body.position.y);rideMax=Mathf.Max(rideMax,body.position.y);}if(Time.time-lastEffect<6)return false;bool moved=liftMax-liftMin>1&&rideMax-rideMin>.8f;Note($"lift={liftMax-liftMin:F2} rider={rideMax-rideMin:F2} moved={moved}");if(!moved)failures++;return true;}
    static void Capture(string name,int w,int h){var cam=Camera.main;if(!cam)return;var rt=RenderTexture.GetTemporary(w,h,24);var prev=cam.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Dir+name+".jpg",tex.EncodeToJPG(85));}finally{cam.targetTexture=prev;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Obj.Destroy(tex);}}
}
