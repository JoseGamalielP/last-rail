using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

// The route sends only keyboard events; it neither changes actor coordinates nor invokes gameplay state directly.
[InitializeOnLoad]
public static class V6MarketLabProbe
{
    private const string Session = "LastRail.V6.PlayLab";
    private static Keyboard keyboard;
    private static Key[] input = Array.Empty<Key>();
    private static IEnumerator<int> route;
    private static string folder;
    private static int width, height, lastFrame;
    private static bool failed;

    static V6MarketLabProbe() => EditorApplication.playModeStateChanged += OnPlay;

    [MenuItem("LAST RAIL/V6/Validar recorrido y capturar Mercado")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(V6MarketLabAuthoring.ScenePath);
        bool small = Array.IndexOf(Environment.GetCommandLineArgs(),"-v6-720") >= 0;
        SessionState.SetInt(Session+"Width",small ? 1280 : 1920);
        SessionState.SetInt(Session+"Height",small ? 720 : 1080);
        SetGameView(small ? 1280 : 1920,small ? 720 : 1080);
        SessionState.SetBool(Session,true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlay(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Session,false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            width=SessionState.GetInt(Session+"Width",1920); height=SessionState.GetInt(Session+"Height",1080);
            folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Documentacion_V6","Evidencia",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+height);
            Directory.CreateDirectory(folder);
            keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.onBeforeUpdate+=Feed;
            Application.logMessageReceived+=OnLog;
            route=Navigate().GetEnumerator(); failed=false; lastFrame=-1;
            EditorApplication.update+=Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode && keyboard != null) Finish("CANCELADO");
    }

    private static void Feed()
    {
        if (InputState.currentUpdateType!=InputUpdateType.Dynamic || keyboard==null) return;
        keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard,new KeyboardState(input));
    }

    private static void OnLog(string message,string stack,LogType type)
    {
        if(type!=LogType.Error && type!=LogType.Assert && type!=LogType.Exception) return;
        if (stack.Contains("UnityEditor.Search.SearchInit")) { Note("EDITOR",message.Replace('\n',' ')); return; }
        failed=true; Note("UNITY_FAIL",message.Replace('\n',' '));
    }

    private static void Tick()
    {
        if (lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        try { if (!route.MoveNext()) { Finish(failed ? "FAIL" : "PASS"); EditorApplication.ExitPlaymode(); } }
        catch(Exception error) { Note("FAIL",error.Message);Finish("FAIL");EditorApplication.ExitPlaymode(); }
    }

    private static void Finish(string result)
    {
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=OnLog;
        InputSystem.onBeforeUpdate-=Feed;
        if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
        keyboard=null; input=Array.Empty<Key>(); route?.Dispose(); route=null;
        SessionState.EraseBool(Session); Note("TOTAL",result);
        Debug.Log($"V6 Mercado: {result}; {folder}");
        if (Array.IndexOf(Environment.GetCommandLineArgs(),"-v6-quit") >= 0)
            EditorApplication.delayCall += () => EditorApplication.Exit(result=="PASS" ? 0 : 1);
    }

    private static IEnumerable<int> Navigate()
    {
        var player=Object.FindFirstObjectByType<PlayerController>();
        var lab=Object.FindFirstObjectByType<V6MarketLab>();
        var door=GameObject.Find("Puerta de calle").GetComponent<Collider2D>();
        var doorArt=door.GetComponent<SpriteRenderer>(); var initial=doorArt.sprite;
        var crateArt=GameObject.Find("Alijo opcional").GetComponent<SpriteRenderer>(); var closed=crateArt.sprite;
        bool Ground() => player.IsGrounded;
        foreach(var f in Wait(()=>Ground() && Screen.width==width && Screen.height==height,"spawn estable y resolución",8))yield return f;
        foreach(var f in Shot("01_Exterior")) yield return f;
        foreach(var f in Move(player,-5.55f))yield return f;
        input=new[]{Key.D}; float until=Time.time+.45f;
        foreach(var f in Wait(()=>Time.time>=until,"contacto de puerta",4))yield return f;
        input=Array.Empty<Key>();
        Require(door.enabled && player.transform.position.x < -5f,"Puerta cerrada detiene a Marco");
        foreach(var f in Tap(Key.E))yield return f;
        Require(!door.enabled && initial!=doorArt.sprite,"E abre, retira colisión y cambia el sprite");
        foreach(var f in Move(player,-3.95f))yield return f;
        foreach(var f in Tap(Key.E))yield return f;
        Require(door.enabled && initial==doorArt.sprite,"Cierre desde el interior restaura sprite y colisión");
        foreach(var f in Tap(Key.E))yield return f;
        Require(!door.enabled,"La puerta puede reabrirse desde el interior");
        foreach(var f in Move(player,-2.3f))yield return f;
        foreach(var f in Tap(Key.E))yield return f;
        Require(lab.PackagesRead==1,"Provisiones en planta baja");
        foreach(var f in Move(player,3.30f))yield return f;
        foreach(var f in Tap(Key.E))yield return f;
        Require(lab.PackagesRead==2,"Combustible en la trastienda");
        foreach(var f in Shot("02_PlantaBaja")) yield return f;
        // Cross under the stair using a separate floor path, then approach its toe at the right boundary.
        foreach(var f in Move(player,10.1f))yield return f;
        foreach(var f in Move(player,2.1f))yield return f;
        Require(player.transform.position.y > -.20f,"Escalera transitable hasta el forjado superior");
        foreach(var f in Tap(Key.E))yield return f;
        Require(lab.PackagesRead==3,"Botiquín en oficina superior");
        foreach(var f in Move(player,-2.45f))yield return f;
        foreach(var f in Tap(Key.E))yield return f;
        Require(closed!=crateArt.sprite,"Alijo opcional cambia de estado");
        foreach(var f in Shot("03_Oficina")) yield return f;
        foreach(var f in Move(player,9.97f))yield return f;
        foreach(var f in Wait(()=>Ground() && player.transform.position.y < -2.85f,"descenso al suelo",5))yield return f;
        Note("PASS","La escalera también permite bajar al suelo");
        foreach(var f in Move(player,2.1f))yield return f;
        foreach(var f in Move(player,-6.19f))yield return f;
        foreach(var f in Wait(()=>Ground() && Mathf.Abs(player.transform.position.y+1.5f)<.15f,"aterrizaje en rellano de retorno",4))yield return f;
        foreach(var f in Move(player,-8f))yield return f;
        foreach(var f in Wait(()=>Ground() && player.transform.position.y < -2.85f,"volver a la calle",4))yield return f;
        float jumpStart = player.transform.position.y;
        foreach(var f in Tap(Key.Space))yield return f;
        foreach(var f in Wait(()=>player.transform.position.y > jumpStart + .15f,"despegue con Espacio",2))yield return f;
        Note("PASS","Salto con Espacio: ascenso físico superior a 0,15 unidades");
        foreach(var f in Wait(Ground,"aterrizaje",4))yield return f;
        foreach(var f in Tap(Key.E))yield return f;
        Require(lab.Returned,"Regreso al andén con tres suministros");
        foreach(var f in Shot("04_Retorno")) yield return f;
    }

    private static IEnumerable<int> Move(PlayerController player,float x)
    {
        bool east=player.transform.position.x<x;
        input=new[]{east?Key.D:Key.A};
        foreach(var f in Wait(()=>east ? player.transform.position.x>=x : player.transform.position.x<=x,$"caminar a x={x:0.00}; origen {player.transform.position}",7))yield return f;
        input=Array.Empty<Key>(); yield return 0; yield return 0;
        Note("POS",player.transform.position.ToString("F2"));
    }

    private static IEnumerable<int> Tap(Key key)
    { input=new[]{key}; yield return 0; yield return 0; input=Array.Empty<Key>(); yield return 0; yield return 0; }

    private static IEnumerable<int> Wait(Func<bool> condition,string label,double timeout)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()) { if(EditorApplication.timeSinceStartup>=end)throw new TimeoutException(label); yield return 0; }
    }

    private static IEnumerable<int> Shot(string name)
    {
        yield return 0; yield return 0;
        string path=Path.Combine(folder,name+".png");
        ScreenCapture.CaptureScreenshot(path);
        foreach(var f in Wait(()=>File.Exists(path) && new FileInfo(path).Length>10000,name,8))yield return f;
        yield return 0;
        byte[] data=File.ReadAllBytes(path);
        int Size(int i)=>(data[i]<<24)|(data[i+1]<<16)|(data[i+2]<<8)|data[i+3];
        Require(Size(16)==width && Size(20)==height,$"PNG {name} a {width}x{height}");
        if(name=="01_Exterior")
        {
            // Upper-left sky patch below the HUD and above the market stall.
            var image=new Texture2D(2,2);
            try
            {
                if (!image.LoadImage(data)) throw new InvalidDataException(path);
                var pixels=image.GetPixels32();
                int dark=0,count=0;
                for(int y=(int)(height*.63f);y<height*.73f;y+=2)
                    for(int x=(int)(width*.07f);x<width*.18f;x+=2)
                    {
                        var p=pixels[y*width+x];
                        if(Math.Max(p.r,Math.Max(p.g,p.b))<12)dark++;
                        count++;
                    }
                Require(dark < count*.10f,$"Cielo visible en ROI exterior ({dark}/{count} casi negros)");
            }
            finally { Object.Destroy(image); }
        }
    }

    private static void Require(bool value,string reason) { if(!value)throw new InvalidOperationException(reason);Note("PASS",reason); }
    private static void Note(string kind,string message)=>File.AppendAllText(Path.Combine(folder,"Recorrido.tsv"),kind+"\t"+message+"\n");

    private static void SetGameView(int w,int h)
    {
        var a=typeof(Editor).Assembly;
        var db=a.GetType("UnityEditor.GameViewSizes");
        var ss=typeof(ScriptableSingleton<>).MakeGenericType(db).GetProperty("instance").GetValue(null);
        var group=db.GetMethod("GetGroup").Invoke(ss,new[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone")});
        var size=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),Enum.ToObject(a.GetType("UnityEditor.GameViewSizeType"),1),w,h,$"Mercado V6 {h}p");
        group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        var type=a.GetType("UnityEditor.GameView");
        var view=EditorWindow.GetWindow(type);
        type.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1);
        view.Show(); view.Focus();
    }
}
