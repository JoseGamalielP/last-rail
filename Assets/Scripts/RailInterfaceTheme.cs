using UnityEngine;

public sealed class RailInterfaceTheme : ScriptableObject
{
    public Texture2D primary, secondary, panel, arrow;
    public Color ink = new Color32(246,228,194,255), accent = new Color32(244,189,103,255), dark = new Color32(25,28,29,227);
    static RailInterfaceTheme cached;
    public static RailInterfaceTheme Current => cached ? cached : cached=Resources.Load<RailInterfaceTheme>("RailInterfaceTheme");
}
