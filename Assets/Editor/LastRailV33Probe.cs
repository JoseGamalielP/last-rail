using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Batch only: cycle the serialised levels in Play, using the regular keyboard controller.
[InitializeOnLoad]
public static class LastRailV33Probe
{
    const string Flag="LR33.Probe", Dir="Documentacion_V33/Evidencias/", Save="LAST_RAIL_V2_CAMPAIGN_1";
    static readonly string[] Scenes={"EstacionDelMercado","CamposDeTrigo","BarrioDeHardware","EstacionCentral","EstacionGenesis","TrenFenix"};
    static int index=-1, frame, shots; static float start, furthest; static Keyboard keyboard; static KeyboardState requested; static bool fed,departed;
    static int lastStage=-1, lastCount=-1,guideIndex=-1; static float mark, markTime, activity,retryTime; static bool guide, retried;
    public static void Guided(){if(!Application.isBatchMode)return;SessionState.SetBool(Flag+"guide",true);Run();File.WriteAllText(Dir+"misiones.txt","");}
    static LastRailV33Probe(){EditorApplication.update+=Tick;}
    public static void Run(){
        if(!Application.isBatchMode)return;
        SessionState.SetBool(Flag+"saved",PlayerPrefs.HasKey(Save)); SessionState.SetString(Flag+"data",PlayerPrefs.GetString(Save));
        Directory.CreateDirectory(Dir);if(!SessionState.GetBool(Flag+"guide",false))File.WriteAllText(Dir+"recorridos.tsv","escena\tinicio\tmáximo\tfinal\n");
        EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[0]+".unity");LastRailV31Validation.Run();SessionState.SetBool(Flag,true);EditorApplication.EnterPlaymode();
    }
    static void End(int code){SessionState.SetBool(Flag,false);if(SessionState.GetBool(Flag+"saved",false))PlayerPrefs.SetString(Save,SessionState.GetString(Flag+"data",""));else PlayerPrefs.DeleteKey(Save);PlayerPrefs.Save();EditorApplication.Exit(code);}
    static void Tick(){if(!SessionState.GetBool(Flag,false)||!Application.isPlaying||!EditorApplication.isPlaying)return;
        try{guide=SessionState.GetBool(Flag+"guide",false);if(guide)GuidedStep();else Step();}catch(System.Exception e){Debug.LogException(e);End(1);}}
    static T Field<T>(object obj,string field)=>(T)obj.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
    static void Note(string text)=>File.AppendAllText(Dir+"misiones.txt",text+"\n");
    static void GuidedStep(){
        if(frame==Time.frameCount)return;frame=Time.frameCount;int i=System.Array.IndexOf(Scenes,SceneManager.GetActiveScene().name);
        if(i<0){End(5);return;}if(i==5){Capture("TrenFenix-1");Note("Embarque desde "+Scenes[guideIndex]);NextGuided();return;}
        var p=Object.FindFirstObjectByType<PlayerController>();if(!p)return;var x=p.transform.position.x;
        if(keyboard==null){keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.onBeforeUpdate+=Feed;}
        if(guideIndex!=i){guideIndex=i;lastStage=lastCount=-1;mark=x;markTime=activity=Time.time;furthest=x;shots=0;Note(Scenes[i]);}Time.timeScale=4;
        object ctl=i==0?(object)Object.FindFirstObjectByType<LastRailPrototype>():Object.FindFirstObjectByType<CampaignStation>();if(ctl==null)return;
        int stage=Field<int>(ctl,i==0?"missionStage":"stage"),count=Field<int>(ctl,i==0?"collectedSupplies":"collected");
        if(stage!=lastStage||count!=lastCount){Note($"x={x:F2} fase={stage} recursos={count}");activity=Time.time;lastStage=stage;lastCount=count;}
        if(!p.ControlEnabled){if(i==4&&LastRailCampaign.Ending!=0){Note("Final "+LastRailCampaign.Ending);End(0);return;}if(!retried){Note("Derrota; se pulsa R");requested=new KeyboardState(Key.R);retried=true;retryTime=Time.unscaledTime;return;}if(Time.unscaledTime-retryTime<2f)return;Note("Sin control tras el intento de reinicio");NextGuided();return;}
        Transform dest=Field<Transform>(ctl,i==0?"npc":"contact");if(stage==1){var pick=Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Where(q=>q.isActiveAndEnabled&&!q.Collected).OrderBy(q=>Mathf.Abs(q.transform.position.x-x)).FirstOrDefault();if(pick)dest=pick.transform;}if(stage==3&&i!=0)dest=Field<Transform>(ctl,"exit");float tx=stage==3&&i==0?-10.4f:dest.position.x;
        if(Mathf.Abs(x-mark)>.18f){mark=x;markTime=Time.time;activity=Time.time;}
        requested=new KeyboardState();float delta=tx-x;if(Mathf.Abs(delta)>.16f)requested.Set(delta>0?Key.D:Key.A,true);
        if(Time.time-markTime>.22f && Time.time%.77f<.28f)requested.Set(Key.Space,true);
        if(Time.time%.38f<.16f)requested.Set(Key.E,true);if(Time.time%.41f<.17f)requested.Set(Key.F,true);if(stage>=2&&Time.time%.47f<.16f)requested.Set(Key.Digit1,true);
        furthest=Mathf.Max(furthest,x);if(x>30+shots*28){Capture(Scenes[i]+"-objetivo-"+(++shots));}
        if(Time.time-activity>12){var body=p.GetComponent<Rigidbody2D>();var hits=new ContactPoint2D[16];int k=body.GetContacts(hits);Note($"Detenido x={x:F2} y={p.transform.position.y:F2}; objetivo x={tx:F2}; contactos: "+string.Join(", ",hits.Take(k).Select(h=>h.collider.name+" / "+h.otherCollider.name)));NextGuided();}
    }
    static void NextGuided(){if(guideIndex>=4){End(0);return;}SceneManager.LoadScene(Scenes[guideIndex+1]);}
    static void Step(){
        if(Time.frameCount==frame)return;frame=Time.frameCount;
        int i=System.Array.IndexOf(Scenes,SceneManager.GetActiveScene().name);if(i<0){End(2);return;}
        if(departed && i!=5){File.AppendAllText(Dir+"viaje.txt",$"Llegada: {Scenes[i]}, combustible {LastRailCampaign.Fuel}, integridad {LastRailCampaign.Integrity}, guardado {LastRailCampaign.HasSave}\n");End(i==1&&LastRailCampaign.HasSave?0:3);return;}
        var p=Object.FindFirstObjectByType<PlayerController>();if(i<5&&!p)return;
        if(index!=i){index=i;start=p?p.transform.position.x:0;furthest=start;shots=0;SessionState.SetFloat(Flag+"time",Time.time);Time.timeScale=3;}
        float elapsed=Time.time-SessionState.GetFloat(Flag+"time",0);if(keyboard==null)keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        if(!fed){InputSystem.onBeforeUpdate+=Feed;fed=true;}
        requested=new KeyboardState(Key.D);if(elapsed%1.15f<.23f)requested.Set(Key.Space,true);if(elapsed%.6f<.18f)requested.Set(Key.F,true);if(elapsed%1.8f<.23f)requested.Set(Key.E,true);
        if(i==5 && elapsed>1){if(!departed)File.WriteAllText(Dir+"viaje.txt",$"Salida: combustible {LastRailCampaign.Fuel}, integridad {LastRailCampaign.Integrity}\n");requested.Set(Key.Enter,true);departed=true;}
        float x=p?p.transform.position.x:0;furthest=Mathf.Max(x,furthest);
        if(shots==0&&elapsed>.5f||shots==1&&x-start>9||shots==2&&x-start>28){Capture(Scenes[i]+"-"+(++shots));}
        if(shots>=3&&shots<7&&x-start>28+(shots-2)*25)Capture(Scenes[i]+"-"+(++shots));
        if(elapsed<(i==5?10f:65f) && (p==null||p.ControlEnabled))return;
        File.AppendAllText(Dir+"recorridos.tsv",$"{Scenes[i]}\t{start:F2}\t{furthest:F2}\t{x:F2}\n");
        if(i==5){End(4);return;}SceneManager.LoadScene(Scenes[i+1]);
    }
    static void Feed(){if(Application.isPlaying && InputState.currentUpdateType==InputUpdateType.Dynamic && keyboard!=null){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,requested);}}
    static void Capture(string name){var cam=Camera.main;if(!cam)return;var rt=RenderTexture.GetTemporary(960,540,24);var target=cam.targetTexture;var active=RenderTexture.active;Texture2D tex=null;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();File.WriteAllBytes(Dir+name+".jpg",tex.EncodeToJPG(90));}
        finally{cam.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);if(tex)Object.Destroy(tex);}}
}
