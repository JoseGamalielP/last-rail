using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Immediate-mode panels use a uniform reference layout, so text remains inside 4:3 and ultrawide screens.
public static class LastRailUI
{
    private static GUIStyle title, normal, small, button, compactButton;
    public static Matrix4x4 Begin()
    {
        var old = GUI.matrix;
        float scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2f, (Screen.height - 720 * scale) / 2f, 0), Quaternion.identity, Vector3.one * scale);
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = true };
            normal = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(normal) { fontSize = 15 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 19, wordWrap = true, padding = new RectOffset(8,8,5,5) };
            compactButton = new GUIStyle(button) { fontSize = 15, padding = new RectOffset(6, 6, 2, 2), alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = RailInterfaceTheme.Current.ink;
            normal.normal.textColor = small.normal.textColor = Color.white;
        }
        return old;
    }
    public static void End(Matrix4x4 old) { GUI.matrix = old; }
    public static void Panel(Rect rect)
    {
        Color previous = GUI.color;
        GUI.color = RailInterfaceTheme.Current.dark;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = RailInterfaceTheme.Current.accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2), Texture2D.whiteTexture);
        GUI.color = previous;
    }
    public static void Title(Rect r, string text) { GUI.Label(r, text, title); }
    public static void Text(Rect r, string text, bool compact = false) { GUI.Label(r, text, compact ? small : normal); }
    public static bool Button(Rect r, string text, bool enabled = true) => DrawButton(r, text, button, enabled);
    public static bool Plate(Rect r,string text,bool enabled,bool primary,bool focused) => DrawButton(r,text,button,enabled,primary,focused);
    public static bool CompactButton(Rect r, string text, bool enabled = true) => DrawButton(r, text, compactButton, enabled);

    private static bool DrawButton(Rect r, string text, GUIStyle style, bool enabled,bool primary=false,bool focused=false)
    {
        bool prior = GUI.enabled;
        GUI.enabled = prior && enabled;
        var theme=RailInterfaceTheme.Current;var color=GUI.color;
        try {
            bool hover=GUI.enabled && r.Contains(Event.current.mousePosition);
            GUI.color=!GUI.enabled?new Color(.54f,.52f,.49f,.85f):hover && Mouse.current!=null && Mouse.current.leftButton.isPressed?new Color(.62f,.54f,.45f):hover?new Color(1,.83f,.58f):Color.white;
            var plate=primary?theme.primary:theme.secondary;
            if(plate) GUI.DrawTexture(r,plate);
            if(focused && GUI.enabled)
            {
                GUI.color=theme.accent;
                GUI.DrawTexture(new Rect(r.x+10,r.y+6,2,r.height-12),Texture2D.whiteTexture);
            }
            GUI.color=GUI.enabled?theme.ink:Color.gray;
            GUI.Label(r,text,style==compactButton?SmallPlateLabel:PlateLabel);
            if(hover && theme.arrow){GUI.color=theme.accent;GUI.DrawTexture(new Rect(r.xMax-26,r.center.y-5,12,10),theme.arrow);}
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        finally { GUI.color=color;GUI.enabled = prior; }
    }
    static GUIStyle plateLabel,smallPlateLabel;
    static GUIStyle PlateLabel=>plateLabel??=new GUIStyle(normal){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
    static GUIStyle SmallPlateLabel=>smallPlateLabel??=new GUIStyle(small){alignment=TextAnchor.MiddleCenter};

    public static void Meter(Rect rect, string label, float value, Color fill)
    {
        Text(new Rect(rect.x, rect.y, rect.width, rect.height - 6), label, true);
        Bar(new Rect(rect.x, rect.yMax - 4, rect.width, 4), value, fill);
    }
    public static void Bar(Rect rect, float value, Color fill)
    {
        Color old = GUI.color; GUI.color = new Color(.15f,.2f,.23f,1); GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = fill; GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width*Mathf.Clamp01(value),rect.height),Texture2D.whiteTexture); GUI.color = old;
    }
    // Pausa y derrota conservan sus atajos. El teclado recorre sólo el par de acciones visible.
    public static bool PairNavigation(ref int index){var e=Event.current;if(e.type!=EventType.KeyDown)return false;
        if(e.keyCode==KeyCode.Tab||e.keyCode==KeyCode.DownArrow||e.keyCode==KeyCode.UpArrow){index=1-index;e.Use();}
        else if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter||e.keyCode==KeyCode.Space){e.Use();return true;}return false;}
    static int defeatFocus,defeatScene;
    public static void Defeat(Action retry)
    {
        var old = Begin();
        Panel(new Rect(355,195,570,330)); Title(new Rect(385,220,510,60), "MARCO HA CAÍDO");
        Text(new Rect(385,290,510,60), "La expedición terminó. Reintentar restaura el punto de llegada a esta estación.");
        int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;if(scene!=defeatScene){defeatScene=scene;defeatFocus=0;}
        bool submit=PairNavigation(ref defeatFocus);
        if (Plate(new Rect(385,370,510,50), "Reintentar  [R]",true,true,defeatFocus==0)||submit&&defeatFocus==0) retry();
        if (Plate(new Rect(385,434,510,50), "Menú principal",true,false,defeatFocus==1)||submit&&defeatFocus==1) LastRailCampaign.ToMenu();
        End(old);
    }
    public static void Expedition(string station,float health,float fuel,int collected,int total,string objective,string prompt,string dialogue)
    {
        if(Event.current.type==EventType.Repaint)ExpeditionHudView.Show(station,health,fuel,collected,total,objective,prompt,dialogue);
    }
    public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
}
