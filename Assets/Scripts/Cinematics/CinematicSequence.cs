using UnityEngine;

[System.Serializable] public class CinematicSlide {
    public Sprite illustration;
    public string title, subtitle;
    [TextArea(3,8)] public string narrative;
    [Min(1)] public float lettersPerSecond=40;
    [Range(.05f,2)] public float transition=.5f;
    [Range(0,.03f)] public float zoom=.018f;
    public Vector2 imageOffset, headerOffset, panelOffset;
    public bool logo=true, map;
}
[CreateAssetMenu(menuName="LAST RAIL/Secuencia cinematográfica")]
public class CinematicSequence : ScriptableObject {
    public CinematicSlide[] slides;
    [Min(.05f)] public float fade=.6f;
}
