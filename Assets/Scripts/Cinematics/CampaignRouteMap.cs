using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CampaignRouteMap : MonoBehaviour {
    public enum State { Locked, Available, Current, Completed }
    public Image[] markers;
    public TMP_Text[] labels;
    public void SetStation(int index,State state){
        Color c=state==State.Current?new Color(1,.76f,.26f):state==State.Completed?new Color(.52f,.86f,.65f):state==State.Available?Color.white:new Color(.64f,.61f,.55f);
        markers[index].color=labels[index].color=c;
        markers[index].rectTransform.localScale=Vector3.one*(state==State.Current?1.35f:1);
    }
}
