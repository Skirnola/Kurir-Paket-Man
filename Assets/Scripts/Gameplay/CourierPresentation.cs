using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-120)]
public sealed class CourierPresentation : MonoBehaviour
{
    public static CourierPresentation Instance { get; private set; }
    private void OnEnable() { Instance = this; }
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite scorePaper, scoreHeading, playAgain, tapeScore, tapeYes, tapeNo, yesHover, noPaper, whitePaper;
    [SerializeField] private GameObject screen;
    [SerializeField] private TextMeshProUGUI score;
    [SerializeField] private Button retryButton, menuButton;
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    private Image Image(string name,Transform parent,Sprite sprite,float x,float y,float w,float h)
    {var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
    private void Awake()
    {
        Instance=this;
        if(screen==null) AssembleScreen(GameObject.Find("Courier UI Canvas").transform);
        retryButton.onClick.AddListener(()=>CourierGameFlow.Instance.StartGame());
        menuButton.onClick.AddListener(()=>CourierGameFlow.Instance.ReturnToMenu());
        screen.SetActive(false);
    }
    public void AssembleScreen(Transform canvas)
    {
        screen=Rect("Game Over - Individual UI Assets",canvas,0,0,1920,1080).gameObject;
        screen.AddComponent<CourierCanvasFit>();
        Image("Score Paper",screen.transform,scorePaper,0,260,624,414);
        Image("Score Tape",screen.transform,tapeScore,0,460,205,81);
        Image("Score Title",screen.transform,scoreHeading,0,335,288,70);
        score=Rect("Session Score",screen.transform,0,195,500,110).gameObject.AddComponent<TextMeshProUGUI>();score.font=font;score.fontSize=86;score.color=new Color32(25,32,59,255);score.alignment=TextAlignmentOptions.Center;score.raycastTarget=false;
        Image("Play Again Title",screen.transform,playAgain,0,-55,355,52);
        retryButton=CreateButton(true,-380,-280);menuButton=CreateButton(false,380,-280);
        screen.SetActive(false);
    }
    private Button CreateButton(bool yes,float x,float y)
    {
        var image=Image(yes?"Yes - Retry":"No - Main Menu",screen.transform,yes?whitePaper:noPaper,x,y,418,146);image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.transition=Selectable.Transition.None;
        TextMeshProUGUI label=null;
        if(yes){label=Rect("Yes Text",image.transform,0,0,350,120).gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.fontSize=56;label.text="Yes";label.color=new Color32(25,32,59,255);label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;}
        Image("Button Tape",image.transform,yes?tapeYes:tapeNo,yes?-160:130,70,216,146);
        var feedback=image.gameObject.AddComponent<CourierButtonFeedback>();feedback.SetArtwork(image,yes?whitePaper:noPaper,yes?yesHover:null,label);
        return button;
    }
    public void ShowGameOver(int points){score.text=points.ToString();StartCoroutine(ShowBlurred());}
    private IEnumerator ShowBlurred(){screen.SetActive(false);CourierGameFlow.Instance.ShowGameOverBlur();yield return new WaitForSecondsRealtime(.25f);screen.SetActive(true);}
    public void HideGameOver(){StopAllCoroutines();if(screen!=null)screen.SetActive(false);}
    private void OnDestroy(){if(Instance==this)Instance=null;}
}
