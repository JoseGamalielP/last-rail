using UnityEngine;

public sealed class V6RoomFacade : MonoBehaviour
{
    [SerializeField] private Vector2 center, size;
    private PlayerController player;
    private SpriteRenderer[] panels;
    private Color[] original;
    private float opacity=1f;

    private void Start()
    {
        player=LastRailScene.Find<PlayerController>(gameObject.scene);
        panels=GetComponentsInChildren<SpriteRenderer>();
        original=new Color[panels.Length];
        for(int i=0;i<panels.Length;i++)original[i]=panels[i].color;
    }

    private void LateUpdate()
    {
        if(!player)return;
        Vector2 delta=(Vector2)transform.InverseTransformPoint(player.transform.position+Vector3.up*.6f)-center;
        float goal=Mathf.Abs(delta.x)<size.x*.5f&&Mathf.Abs(delta.y)<size.y*.5f ? .09f : .92f;
        if(Mathf.Approximately(goal,opacity))return;
        opacity=Mathf.MoveTowards(opacity,goal,Time.deltaTime*6f);
        for(int i=0;i<panels.Length;i++){var c=original[i];c.a*=opacity;panels[i].color=c;}
    }
}
