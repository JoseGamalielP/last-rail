using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Immediate-mode panels use a uniform reference layout, so text remains inside 4:3 and ultrawide screens.
public static class LastRailUI
{
    private static GUIStyle title, normal, small, button;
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
            title.normal.textColor = new Color(.52f, .92f, .95f);
            normal.normal.textColor = small.normal.textColor = Color.white;
        }
        return old;
    }
    public static void End(Matrix4x4 old) { GUI.matrix = old; }
    public static void Panel(Rect rect)
    {
        Color previous = GUI.color;
        GUI.color = new Color(.025f, .055f, .07f, .94f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(.18f, .65f, .72f, 1);
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2), Texture2D.whiteTexture);
        GUI.color = previous;
    }
    public static void Title(Rect r, string text) { GUI.Label(r, text, title); }
    public static void Text(Rect r, string text, bool compact = false) { GUI.Label(r, text, compact ? small : normal); }
    public static bool Button(Rect r, string text, bool enabled = true)
    {
        bool prior = GUI.enabled; GUI.enabled = prior && enabled;
        bool clicked = GUI.Button(r, text, button); GUI.enabled = prior; return clicked;
    }
    public static void Bar(Rect rect, float value, Color fill)
    {
        Color old = GUI.color; GUI.color = new Color(.15f,.2f,.23f,1); GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = fill; GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width*Mathf.Clamp01(value),rect.height),Texture2D.whiteTexture); GUI.color = old;
    }
    public static void Defeat(Action retry)
    {
        var old = Begin();
        Panel(new Rect(355,195,570,330)); Title(new Rect(385,220,510,60), "MARCO HA CAÍDO");
        Text(new Rect(385,290,510,60), "La expedición terminó. Reintentar restaura el punto de llegada a esta estación.");
        if (Button(new Rect(385,370,510,50), "Reintentar  [R]")) retry();
        if (Button(new Rect(385,434,510,50), "Menú principal")) LastRailCampaign.ToMenu();
        End(old);
    }
    public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
}
