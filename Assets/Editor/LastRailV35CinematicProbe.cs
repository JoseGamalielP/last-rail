using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Obj=UnityEngine.Object;

[InitializeOnLoad] public static class LastRailV35CinematicProbe {
    static string Dir => Array.IndexOf(Environment.GetCommandLineArgs(), "-lr45Regression") >= 0 ? "Verificacion_V45/Cinematica/" : "Verificacion_V35/";static Keyboard kb;static Mouse mouse;static Key key;static bool down;static Vector2 point;static int frame,age;static double began;static Queue<Action> jobs;static RenderTexture rt;
    static CinematicController C=>Obj.FindFirstObjectByType<CinematicController>();static string Scene=>SceneManager.GetActiveScene().name;
    static LastRailV35CinematicProbe(){EditorApplication.update+=Tick;}
    public static void Run(){if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-lr34QA"))throw new Exception("Use isolated QA key");Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"pruebas.txt",Application.unityVersion+"\n");EditorSceneManager.OpenScene("Assets/Scenes/MenuPrincipal.unity");SessionState.SetBool("lr35",true);EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string what){File.AppendAllText(Dir+"pruebas.txt",(ok?"OK ":"ERROR ")+what+"\n");if(!ok)throw new Exception(what);}
    static void Job(Action a)=>jobs.Enqueue(a);
    static void Wait(int frames){for(int i=0;i<frames;i++)Job(()=>{});}
    static void Press(Key k){Job(()=>key=k);Wait(2);Job(()=>key=Key.None);Wait(2);}
    static void Click(Func<Button> find){bool received=false;Job(()=>{Canvas.ForceUpdateCanvases();var b=find();b.onClick.AddListener(()=>received=true);point=RectTransformUtility.WorldToScreenPoint(Camera.main,b.transform.position);var es=UnityEngine.EventSystems.EventSystem.current;var hits=new List<UnityEngine.EventSystems.RaycastResult>();es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es){position=point},hits);Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==b,"raycast "+b.name+" en "+point+" → "+(hits.Count>0?hits[0].gameObject.name:"ninguno"));});Wait(5);Job(()=>down=true);Wait(5);Job(()=>down=false);Wait(5);Job(()=>Check(received,"evento onClick recibido"));}
    static void Ready(){Job(()=>{if(!C||C.Busy)throw new Yield();});}
    class Yield:Exception{}
    static void Size(int w,int h){Job(()=>{var cam=Camera.main;if(rt){cam.targetTexture=null;rt.Release();Obj.Destroy(rt);}rt=new RenderTexture(w,h,24);cam.targetTexture=rt;});Wait(3);}
    static void Snap(string name){Job(()=>{Camera.main.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+name+".jpg",t.EncodeToJPG(90));RenderTexture.active=old;Obj.Destroy(t);});}
    static void Release(){Job(()=>{if(Camera.main)Camera.main.targetTexture=null;if(rt){rt.Release();Obj.Destroy(rt);rt=null;}});Wait(3);}
    static void Setup(){began=EditorApplication.timeSinceStartup;jobs=new Queue<Action>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;kb=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();InputSystem.onBeforeUpdate+=Feed;
        PlayerPrefs.DeleteKey("LAST_RAIL_V34_QA");Wait(5);Press(Key.Enter);Ready();Job(()=>Check(C.Page==0&&!C.previous.interactable,"Nueva partida abre 1/9; Anterior desactivado"));Job(()=>Check(C.narrative.maxVisibleCharacters<C.narrative.textInfo.characterCount,"escritura progresiva activa"));Click(()=>C.next);Job(()=>Check(C.Page==0&&C.narrative.maxVisibleCharacters==C.narrative.textInfo.characterCount,"clic completa sin avanzar"));Click(()=>C.next);Ready();Job(()=>Check(C.Page==1,"clic avanza"));Press(Key.LeftArrow);Ready();Job(()=>Check(C.Page==0,"flecha izquierda retrocede"));Press(Key.Escape);Job(()=>Check(C.confirmation.activeSelf,"Escape abre confirmación"));Click(()=>C.cancel);Job(()=>Check(!C.confirmation.activeSelf&&C.Page==0,"clic cancela omisión"));
        for(int j=0;j<9;j++){int i=j;if(i>0){Press(Key.RightArrow);if(i==2){Job(()=>Check(C.Busy,"transición en curso"));Press(Key.RightArrow);Press(Key.Space);}Ready();}Press(Key.Space);Job(()=>Check(C.Page==i&&C.counter.text==$"{i+1} / 9"&&C.route.gameObject.activeSelf==(i==6),"contador y mapa "+(i+1)));Size(1920,1080);Snap($"{i+1:00}");if(i==7){Size(1366,768);Snap("08-1366");Size(1024,768);Snap("08-4x3");}Release();}
        Job(()=>Check(C.start.gameObject.activeSelf&&!C.next.gameObject.activeSelf,"Comenzar exclusivo en 9/9"));Click(()=>C.start);Job(()=>{if(Scene!="EstacionDelMercado")throw new Yield();Check(Obj.FindFirstObjectByType<PlayerController>()!=null,"Comenzar carga Mercado con Marco");LastRailCampaign.ToMenu();});Wait(8);Press(Key.C);Job(()=>Check(Scene=="EstacionDelMercado","Continuar restaura Mercado directamente"));Job(()=>LastRailCampaign.ToMenu());Wait(5);Press(Key.Enter);Job(()=>Check(Scene=="MenuPrincipal","confirmación de sobrescritura"));Press(Key.Enter);Ready();Click(()=>C.skip);Job(()=>Check(C.confirmation.activeSelf,"clic Omitir"));Click(()=>C.confirm);Job(()=>{if(Scene!="EstacionDelMercado")throw new Yield();Check(true,"confirmar omisión carga Mercado");});}
    static void Feed(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;kb.MakeCurrent();mouse.MakeCurrent();InputSystem.QueueStateEvent(kb,key==Key.None?new KeyboardState():new KeyboardState(key));InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=(ushort)(down?1:0)});}
    static void Tick(){if(!Application.isPlaying||!SessionState.GetBool("lr35",false)||frame==Time.frameCount)return;frame=Time.frameCount;try{if(jobs==null)Setup();if(EditorApplication.timeSinceStartup-began>120)throw new Exception("Timeout scene="+Scene+" page="+(C?C.Page:-1));if(jobs.Count==0){SessionState.SetBool("lr35",false);EditorApplication.Exit(0);return;}jobs.Peek()();jobs.Dequeue();}catch(Yield){}catch(Exception e){File.AppendAllText(Dir+"pruebas.txt",e+"\n");SessionState.SetBool("lr35",false);EditorApplication.Exit(1);}}
}
