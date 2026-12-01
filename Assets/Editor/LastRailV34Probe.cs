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
    static string Dir=>Environment.GetCommandLineArgs().Contains("-lr35Regression")?"Verificacion_V35/Regresion/":"Verificacion_V34/";
    static string mode,scene,log; static int choice,frame,stage=-1,qty=-1,shot,attempt,room,phase;
    static float since,mark,lastMove,health=100,lastEffect;static Keyboard kb;static KeyboardState cmd;
    static Transform[] rooms;static float from,cacheX;static int dir,failures,mechanic;static bool retrySeen;static float liftMin,liftMax,rideMin,rideMax;
    static LastRailV34Probe(){EditorApplication.update+=Tick;}
    static string Arg(string k,string fallback){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,k);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
    public static void Run(){if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-lr34QA"))throw new Exception("Batch QA only");mode=Arg("-lrMode","campaign");choice=int.Parse(Arg("-lrChoice","1"));log=Dir+mode+choice+".tsv";Directory.CreateDirectory(Dir);File.WriteAllText(log,"scene\tevent\n");if(mode=="seed")PlayerPrefs.DeleteKey(KeyQA);if(mode=="branch"){PlayerPrefs.SetString(KeyQA,File.ReadAllText(Dir+"genesis.checkpoint"));PlayerPrefs.Save();}EditorSceneManager.OpenScene("Assets/Scenes/"+(mode=="routes"?LastRailCampaign.Scenes[0]:LastRailCampaign.MenuScene)+".unity");SessionState.SetBool("LR34",true);EditorApplication.EnterPlaymode();}
    static T F<T>(object o,string k)=>(T)o.GetType().GetField(k,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
    static void Note(string msg)=>File.AppendAllText(log,scene+"\t"+msg+"\n");
    static void End(int code){Note("exit="+code);SessionState.SetBool("LR34",false);EditorApplication.Exit(code);}
    static bool Pulse(float p)=>Time.time%p<p*.48f;
    static void Feed(){if(InputState.currentUpdateType==InputUpdateType.Dynamic && kb!=null){kb.MakeCurrent();InputSystem.QueueStateEvent(kb,cmd);}}
    static void Tick(){if(!SessionState.GetBool("LR34",false)||!Application.isPlaying||Time.frameCount==frame)return;frame=Time.frameCount;try{Step();}catch(Exception e){Note(e.ToString());End(9);}}
    static void Step(){if(kb==null){mode=Arg("-lrMode","campaign");choice=int.Parse(Arg("-lrChoice","1"));log=Dir+mode+choice+".tsv";kb=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.onBeforeUpdate+=Feed;}
        cmd=new KeyboardState();string n=SceneManager.GetActiveScene().name;if(n!=scene){scene=n;stage=qty=-1;since=lastMove=Time.time;shot=0;health=LastRailCampaign.Health;rooms=null;room=phase=0;Note("load; hp="+health+" fuel="+LastRailCampaign.Fuel);}Time.timeScale=3;
        float elapsed=Time.time-since;if(elapsed<.45f)return;
        if(scene==LastRailCampaign.MenuScene){if(shot==0){Capture("Menu",1280,720);shot++;}cmd.Set(mode=="seed"?Key.Enter:Key.C,Pulse(.42f));if(elapsed>8)End(2);return;}
        if(mode=="seed"){Note("new game saved="+LastRailCampaign.HasSave);End(LastRailCampaign.HasSave?0:2);return;}
        if(scene==LastRailCampaign.TrainScene){if(shot==0){Capture("Fenix",1280,720);shot++;}if(elapsed<2)cmd.Set(Key.Digit1,Pulse(.45f));else if(elapsed<3.5f)cmd.Set(Key.Digit2,Pulse(.45f));else if(elapsed<4.5f)cmd.Set(Key.Digit3,Pulse(.4f));else cmd.Set(Key.Enter,Pulse(.4f));if(elapsed>15)End(3);return;}
        var p=Obj.FindFirstObjectByType<PlayerController>();if(!p)return;if(mode=="routes"){Route(p);return;}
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
        Transform goal=F<Transform>(c,i==0?"npc":"contact");if(st==1){var item=Obj.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Where(a=>a.isActiveAndEnabled&&!a.Collected).OrderBy(a=>Mathf.Abs(a.transform.position.x-x)).FirstOrDefault();if(item)goal=item.transform;}if(st==3&&i!=0)goal=F<Transform>(c,"exit");float tx=st==3&&i==0?-10.4f:goal.position.x;
        float delta=tx-x;if(Mathf.Abs(x-mark)>.2f){mark=x;lastMove=Time.time;}if(Mathf.Abs(delta)>.13f)cmd.Set(delta>0?Key.D:Key.A,true);cmd.Set(Key.F,Pulse(.38f));cmd.Set(Key.E,Pulse(.34f));cmd.Set(i==4&&st==3?(choice==3?Key.Digit3:choice==2?Key.Digit2:Key.Digit1):Key.Digit1,Pulse(.39f));if(Time.time-lastMove>.26f)cmd.Set(Key.Space,Pulse(.79f));
        if(x>20+shot*48){Capture(scene+"-"+shot,960,540);shot++;}if(Time.time-lastMove>15||elapsed>650){Note($"stalled {x:F2} target={tx:F2}");End(5);}}
    static void Route(PlayerController p){if(rooms==null){rooms=Obj.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Interior ·")).OrderBy(t=>t.position.x).ToArray();if(rooms.Length!=7)throw new Exception("room count");}
        if(room>=7){if(!Mechanics(p))return;mechanic=0;int i=Array.IndexOf(LastRailCampaign.Scenes,scene);if(i==4){End(failures==0?0:6);return;}SceneManager.LoadScene(LastRailCampaign.Scenes[i+1]);return;}
        var r=rooms[room];var cache=r.Find("Auxilio de exploración [E]");var stair=r.Find("Escalera de acceso");var body=p.GetComponent<Rigidbody2D>();if(phase==0){dir=stair&&stair.gameObject.activeSelf?(stair.position.x<r.position.x?1:-1):1;float span=stair&&stair.gameObject.activeSelf?Mathf.Abs(stair.position.x-r.position.x)+stair.GetComponent<SpriteRenderer>().bounds.extents.x:3;from=r.position.x-dir*(span+.55f);cacheX=cache.position.x;body.position=new Vector2(from,r.position.y+.35f);body.linearVelocity=Vector2.zero;phase=1;lastEffect=Time.time;return;}
        bool used=F<bool>(cache.GetComponent<V3Mechanism>(),"activated");float x=body.position.x;float dx=(phase==1?cacheX:from)-x;cmd.Set(Key.E,Pulse(.32f));cmd.Set(Key.F,Pulse(.38f));if(Mathf.Abs(dx)>.13f)cmd.Set(dx>0?Key.D:Key.A,true);if(!used&&Time.time-lastEffect>2)cmd.Set(Key.Space,Pulse(.87f));if(phase==1&&used){Note($"sector={room+1} reached x={x:F2} y={body.position.y:F2}");phase=2;lastEffect=Time.time;if(room==1||room==4)Capture(scene+"-ruta"+room,room==1?800:1260,room==1?600:540);}
        Camera.main.aspect=room==1?4f/3:room==4?21f/9:16f/9;
        if(Mathf.Abs(x-mark)>.16f){mark=x;lastMove=Time.time;}if(phase==2&&Time.time-lastMove>.32f&&Mathf.Abs(dx)>.3f)cmd.Set(Key.Space,Pulse(.78f));
        if(phase==2&&Mathf.Abs(dx)<.3f&&p.IsGrounded||Time.time-lastEffect>10||!p.ControlEnabled){bool ok=phase==2&&Mathf.Abs(dx)<.3f&&p.IsGrounded;if(!ok)failures++;Note($"sector={room+1} cache={used} return={ok} hpControl={p.ControlEnabled} x={x:F2} target={from:F2}");room++;phase=0;}}
    static bool Mechanics(PlayerController p){var ms=Obj.FindObjectsByType<V3Mechanism>(FindObjectsSortMode.None);var body=p.GetComponent<Rigidbody2D>();var bar=ms.First(a=>a.name.StartsWith("Barricada rompible"));var hazard=ms.First(a=>a.name.StartsWith("Peligro intermitente"));var lift=ms.FirstOrDefault(a=>F<V3Mechanism.MechanismKind>(a,"kind")==V3Mechanism.MechanismKind.Lift);object c=scene==LastRailCampaign.Scenes[0]?(object)Obj.FindFirstObjectByType<LastRailPrototype>():Obj.FindFirstObjectByType<CampaignStation>();
        if(mechanic==0){body.position=(Vector2)bar.transform.position+Vector2.left*.7f;body.linearVelocity=Vector2.zero;lastEffect=Time.time;mechanic++;return false;}
        if(mechanic==1){cmd.Set(Key.F,Pulse(.41f));if(Time.time-lastEffect<2.7f)return false;bool ok=!bar.GetComponent<Collider2D>().enabled;Note("destructible_open="+ok);if(!ok)failures++;health=F<float>(c,"health");lastEffect=Time.time;mechanic++;}
        if(mechanic==2){var h=hazard.GetComponent<Collider2D>();body.position=(Vector2)h.bounds.center-Vector2.up*.25f;body.linearVelocity=Vector2.zero;if(Time.time-lastEffect<5)return false;bool ok=h.isTrigger&&F<float>(c,"health")<health;Note("hazard_trigger_damage="+ok);if(!ok)failures++;if(!lift)return true;var b=lift.GetComponent<Collider2D>().bounds;body.position=new Vector2(b.center.x,b.max.y+.06f);body.linearVelocity=Vector2.zero;lastEffect=Time.time;liftMin=rideMin=float.MaxValue;liftMax=rideMax=float.MinValue;mechanic++;return false;}
        if(Time.time-lastEffect>.4f){liftMin=Mathf.Min(liftMin,lift.transform.position.y);liftMax=Mathf.Max(liftMax,lift.transform.position.y);rideMin=Mathf.Min(rideMin,body.position.y);rideMax=Mathf.Max(rideMax,body.position.y);}if(Time.time-lastEffect<6)return false;bool moved=liftMax-liftMin>1&&rideMax-rideMin>.8f;Note($"lift={liftMax-liftMin:F2} rider={rideMax-rideMin:F2} moved={moved}");if(!moved)failures++;return true;}
    static void Capture(string name,int w,int h){var cam=Camera.main;if(!cam)return;var rt=RenderTexture.GetTemporary(w,h,24);var prev=cam.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Dir+name+".jpg",tex.EncodeToJPG(85));}finally{cam.targetTexture=prev;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Obj.Destroy(tex);}}
}
