using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;

public class CinematicController : MonoBehaviour {
    public CinematicSequence sequence;
    [SerializeField] private CinematicSequence arrivals;
    [SerializeField] private CinematicSequence endings;
    private bool IsEnding => sequence == endings;
    private bool SinglePage => IsArrival || IsEnding;
    private int arrivalIndex = -1;
    private bool IsArrival => arrivalIndex >= 0;
    public Image art, fade, backdrop;
    public RectTransform header, panel;
    public GameObject logo, confirmation;
    public TMP_Text title, subtitle, narrative, counter;
    public Button previous, next, start, skip, cancel, confirm;
    public CampaignRouteMap route;
    public CanvasGroup headings;
    public UnityEvent onSlideShown;
    public int Page {get;private set;}
    public bool Busy=>motion!=Motion.Read;
    enum Motion{Opening,Read,Out,In,Exit}
    Motion motion; int target, chars, lastFrame=-1; float time,revealed,age;Vector2 headerHome,panelHome;
    CinematicSlide Slide=>sequence.slides[Page];
    void Start(){headerHome=header.anchoredPosition;panelHome=panel.anchoredPosition;previous.onClick.AddListener(Previous);next.onClick.AddListener(Advance);start.onClick.AddListener(Advance);skip.onClick.AddListener(Skip);cancel.onClick.AddListener(Cancel);confirm.onClick.AddListener(Exit);confirmation.SetActive(false);
        arrivalIndex = LastRailCampaign.ConsumeArrival();
        if (IsArrival) sequence = arrivals;
        else if (LastRailCampaign.Ending > 0) sequence = endings;
        Show(IsEnding ? LastRailCampaign.Ending - 1 : IsArrival ? arrivalIndex : 0);Begin(Motion.Opening);Alpha(1);}
    void Alpha(float a){fade.color=new Color(0,0,0,a);}
    void Show(int page){Page=page;var s=Slide;art.sprite=s.illustration;art.rectTransform.anchoredPosition=s.imageOffset;art.rectTransform.localScale=Vector3.one;header.anchoredPosition=headerHome+s.headerOffset;panel.anchoredPosition=panelHome+s.panelOffset;title.text=s.title;subtitle.text=s.subtitle;narrative.text=s.narrative;narrative.maxVisibleCharacters=int.MaxValue;narrative.ForceMeshUpdate();chars=narrative.textInfo.characterCount;narrative.maxVisibleCharacters=0;revealed=age=0;counter.text=$"{Page+1} / {sequence.slides.Length}";logo.SetActive(s.logo);route.gameObject.SetActive(s.map);if(s.map)for(int i=0;i<route.markers.Length;i++)route.SetStation(i,i==0?CampaignRouteMap.State.Current:CampaignRouteMap.State.Locked);previous.interactable=page>0;bool last=page==sequence.slides.Length-1;next.gameObject.SetActive(!last);start.gameObject.SetActive(last);if (SinglePage)
        {
            counter.text = IsEnding ? "Epílogo" : $"Estación {Page + 1} / {sequence.slides.Length}";
            previous.gameObject.SetActive(false);
            skip.gameObject.SetActive(false);
            start.gameObject.SetActive(false);
            next.gameObject.SetActive(true);
            if (IsEnding) next.GetComponentInChildren<TMP_Text>(true).text = "Menú principal";
            next.Select();
        }
        onSlideShown?.Invoke();}
    void Begin(Motion m){motion=m;time=0;fade.raycastTarget=m!=Motion.Read;if(backdrop&&backdrop.sprite!=art.sprite){backdrop.sprite=art.sprite;backdrop.GetComponent<AspectRatioFitter>().aspectRatio=art.sprite.rect.width/art.sprite.rect.height;}}
    bool Accept(){if(Busy||lastFrame==Time.frameCount)return false;lastFrame=Time.frameCount;return true;}
    public void Advance(){if(confirmation.activeSelf||!Accept())return;if(narrative.maxVisibleCharacters<chars){revealed=chars;narrative.maxVisibleCharacters=chars;return;}if(SinglePage || Page==sequence.slides.Length-1)Begin(Motion.Exit);else{target=Page+1;Begin(Motion.Out);}}
    public void Previous(){if(SinglePage||Page==0||confirmation.activeSelf||!Accept())return;target=Page-1;Begin(Motion.Out);}
    public void Skip(){if(!SinglePage&&!confirmation.activeSelf&&Accept())confirmation.SetActive(true);}
    public void Cancel(){if(confirmation.activeSelf&&Accept())confirmation.SetActive(false);}
    public void Exit(){if(confirmation.activeSelf&&Accept()){confirmation.SetActive(false);Begin(Motion.Exit);}}
    void Update(){float dt=Time.unscaledDeltaTime;time+=dt;if(Busy){float duration=motion==Motion.Opening||motion==Motion.Exit?sequence.fade:Slide.transition*.5f;float t=Mathf.Clamp01(time/Mathf.Max(.01f,duration));bool incoming=motion==Motion.Opening||motion==Motion.In;Alpha(incoming?1-t:t);headings.alpha=incoming?t:1-t;if(t<1)return;if(motion==Motion.Exit){enabled=false;if (IsEnding) LastRailCampaign.ToMenu();
            else if (IsArrival) SceneManager.LoadScene(LastRailCampaign.Scenes[arrivalIndex]);
            else LastRailCampaign.ShowArrival(0);return;}if(motion==Motion.Out){Show(target);Begin(Motion.In);}else Begin(Motion.Read);return;}
        var k=Keyboard.current;if(confirmation.activeSelf){if(k!=null){if(k.escapeKey.wasPressedThisFrame)Cancel();else if(k.enterKey.wasPressedThisFrame)Exit();}return;}
        age+=dt;float drift=Mathf.Clamp01(age/18)*Slide.zoom;art.rectTransform.localScale=Vector3.one*(1+drift);art.rectTransform.anchoredPosition=Slide.imageOffset+Vector2.right*(drift*90);revealed+=dt*Slide.lettersPerSecond;narrative.maxVisibleCharacters=Mathf.Min(chars,(int)revealed);
        if(k==null)return;if(k.escapeKey.wasPressedThisFrame)Skip();else if(k.leftArrowKey.wasPressedThisFrame)Previous();else if(!SinglePage && k.rightArrowKey.wasPressedThisFrame && Page<sequence.slides.Length-1){if(Accept()){target=Page+1;Begin(Motion.Out);}}else if(k.spaceKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)Advance();
    }
}
