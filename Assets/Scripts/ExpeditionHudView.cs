using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Presentation only. Expedition supplies the same strings and counters as the old HUD.
internal sealed class ExpeditionHudView : MonoBehaviour
{
    static ExpeditionHudView current;
    Canvas canvas;
    TMP_Text place, healthValue, fuelValue, goal, count, prompt, dialogue;
    Image hp, fuel;
    int seen;
    void OnEnable()=>SceneManager.activeSceneChanged+=SceneChanged;
    void OnDisable()=>SceneManager.activeSceneChanged-=SceneChanged;
    void SceneChanged(Scene previous,Scene next){if(gameObject.scene!=next){canvas.enabled=false;if(current==this)current=null;Destroy(gameObject);}}
    void OnDestroy(){if(current==this)current=null;}
    static RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size){
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;return r;
    }
    static Image Paint(RectTransform r,Color c){var im=r.gameObject.AddComponent<Image>();im.raycastTarget=false;im.color=c;return im;}
    RectTransform Panel(string name,Vector2 anchor,Vector2 pos,float width,float height){var r=Box(transform,name,anchor,anchor,pos,new Vector2(width,height));Paint(r,RailInterfaceTheme.Current.dark);Paint(Box(r,"Filete",Vector2.up,Vector2.up,Vector2.zero,new Vector2(width,1.5f)),RailInterfaceTheme.Current.accent);return r;}
    static TMP_Text Label(RectTransform r,string name,float x,float y,float width,float height,float font,bool accent=false){var t=Box(r,name,Vector2.up,Vector2.up,new Vector2(x,-y),new Vector2(width,height)).gameObject.AddComponent<TextMeshProUGUI>();t.raycastTarget=false;t.fontSize=font;t.alignment=TextAlignmentOptions.MidlineLeft;t.color=accent?RailInterfaceTheme.Current.accent:RailInterfaceTheme.Current.ink;t.richText=false;return t;}
    static Image Meter(RectTransform r,float x,float width,Color c){var track=Box(r,"Nivel",Vector2.up,Vector2.up,new Vector2(x,-54),new Vector2(width,3));Paint(track,new Color(.25f,.25f,.23f));var bar=Paint(Box(track,"Actual",Vector2.up,Vector2.up,Vector2.zero,track.sizeDelta),c);return bar;}
    void Awake(){canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var s=gameObject.AddComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1280,720);s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var a=Panel("Estado",Vector2.up,new Vector2(24,-20),286,66);
        place=Label(a,"Estación",12,3,262,25,16,true);
        healthValue=Label(a,"Salud",12,29,111,22,16);
        fuelValue=Label(a,"Combustible",133,29,141,22,16);
        hp=Meter(a,12,108,new Color(.53f,.78f,.55f));
        fuel=Meter(a,133,141,RailInterfaceTheme.Current.accent);
        var b=Panel("Hoja de ruta",Vector2.one,new Vector2(-24,-20),340,80);
        Label(b,"Objetivo etiqueta",12,5,120,20,15,true).text="OBJETIVO";
        count=Label(b,"Suministros",139,5,189,20,15,true);
        count.alignment=TextAlignmentOptions.MidlineRight;
        goal=Label(b,"Objetivo",12,26,316,48,18);
        goal.enableAutoSizing=true;goal.fontSizeMin=15;goal.fontSizeMax=18;
        prompt=Label(Panel("Interacción",new Vector2(.5f,0),new Vector2(0,76),520,40),"Aviso",12,1,496,38,19,true);prompt.alignment=TextAlignmentOptions.Center;
        dialogue=Label(Panel("Transmisión",new Vector2(.5f,0),new Vector2(0,18),770,50),"Diálogo",14,1,742,48,17);dialogue.alignment=TextAlignmentOptions.Center;
    }
    public static void Show(string station,float health,float stock,int collected,int total,string objective,string notice,string line)
    {
        if(!current) current=new GameObject("Fénix · instrumentos",typeof(RectTransform)).AddComponent<ExpeditionHudView>();
        var hud=current;
        hud.seen=Time.frameCount;
        hud.canvas.enabled=Time.timeScale>0;
        hud.place.text=station.ToUpperInvariant();
        hud.healthValue.text=$"Salud  {health:0}";
        hud.fuelValue.text=$"Combustible  {stock:0}";
        SetLevel(hud.hp,health);
        SetLevel(hud.fuel,stock);
        hud.count.text=$"SUMINISTROS  {collected}/{total}";
        hud.goal.text=objective;
        hud.prompt.text=notice;
        hud.dialogue.text=line;
        bool hasDialogue=!string.IsNullOrWhiteSpace(line);
        var promptPanel=(RectTransform)hud.prompt.transform.parent;
        promptPanel.anchoredPosition=new Vector2(0,hasDialogue?76:18);
        promptPanel.gameObject.SetActive(!string.IsNullOrWhiteSpace(notice));
        hud.dialogue.transform.parent.gameObject.SetActive(hasDialogue);
    }

    static void SetLevel(Image bar,float value)
    {
        var dimensions=((RectTransform)bar.transform.parent).sizeDelta;
        dimensions.x*=Mathf.Clamp01(value/100);
        bar.rectTransform.sizeDelta=dimensions;
    }
    void LateUpdate(){if(Time.frameCount-seen>1||Time.timeScale==0)canvas.enabled=false;}
}
