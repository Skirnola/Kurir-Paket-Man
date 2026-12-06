using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

public sealed class CourierGraphicsSettings : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Shader sunRaysShader;
    private UniversalRenderPipelineAsset original, runtime;
    private int quality;
    private bool farShadows, rays, soft;
    private Material raysMaterial;
    private TextMeshProUGUI qualityLabel;
    public int QualityLevel => quality;
    public bool SunRaysEnabled => rays;
    public float ShadowDistance => runtime.shadowDistance;
    private RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;}
    private TextMeshProUGUI Label(string name,Transform parent,float x,float y,float w,string text)
    {var t=Rect(name,parent,x,y,w,45).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=29;t.text=text;t.color=new Color32(25,32,59,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    private void Awake()
    {
        original=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;runtime=Instantiate(original);runtime.name="Boxman Runtime Graphics";QualitySettings.renderPipeline=runtime;
        quality=PlayerPrefs.GetInt("Boxman.GraphicsQuality",0);farShadows=PlayerPrefs.GetInt("Boxman.FarShadows",0)==1;rays=PlayerPrefs.GetInt("Boxman.SunRays",0)==1;soft=PlayerPrefs.GetInt("Boxman.SoftShadows",1)==1;
        var canvas=GameObject.Find("Courier UI Canvas").transform;
        var settings=System.Array.Find(canvas.GetComponentsInChildren<Transform>(true),t=>t.name=="Settings");
        var group=Rect("Graphics Options",settings,960,-640,850,250);group.anchorMin=group.anchorMax=new Vector2(0,1);
        var image=Rect("Quality Preset",group,0,85,610,52).gameObject.AddComponent<Image>();image.color=new Color(1,.72f,.36f);var button=image.gameObject.AddComponent<Button>();button.onClick.AddListener(()=>SetQuality((quality+1)%3));image.gameObject.AddComponent<CourierButtonFeedback>();qualityLabel=Label("Quality Label",image.transform,0,0,600,"");
        MakeToggle(group,"Far shadows",20,farShadows,v=>{farShadows=v;Apply();});MakeToggle(group,"Sun rays",-40,rays,v=>{rays=v;Apply();});MakeToggle(group,"Soft shadows",-100,soft,v=>{soft=v;Apply();});
        var rayRect=Rect("Optional Sun Rays",canvas,0,0,1920,1080);rayRect.anchorMin=Vector2.zero;rayRect.anchorMax=Vector2.one;rayRect.offsetMin=rayRect.offsetMax=Vector2.zero;rayRect.SetAsFirstSibling();var rayImage=rayRect.gameObject.AddComponent<Image>();rayImage.raycastTarget=false;raysMaterial=new Material(sunRaysShader);rayImage.material=raysMaterial;
        Apply();
    }
    private void MakeToggle(Transform group,string title,float y,bool value,UnityEngine.Events.UnityAction<bool> changed)
    {var box=Rect(title,group,-240,y,34,34).gameObject.AddComponent<Image>();box.color=Color.white;var fill=Rect("Enabled",box.transform,0,0,24,24).gameObject.AddComponent<Image>();fill.color=new Color(1,.6f,.15f);var toggle=box.gameObject.AddComponent<Toggle>();toggle.targetGraphic=box;toggle.graphic=fill;toggle.isOn=value;toggle.onValueChanged.AddListener(changed);Label(title+" Label",group,10,y,420,title);}
    public void SetQuality(int value){quality=Mathf.Clamp(value,0,2);Apply();}
    public void SetSunRays(bool value){rays=value;Apply();}
    public void SetFarShadows(bool value){farShadows=value;Apply();}
    private void Apply()
    {
        runtime.renderScale=quality==2?1.25f:quality==1?1.1f:1f;runtime.msaaSampleCount=quality==2?8:4;
        runtime.shadowDistance=farShadows?(quality==2?320:200):80;runtime.mainLightShadowmapResolution=quality>=1?4096:2048;if(RenderSettings.sun!=null)RenderSettings.sun.shadows=soft?LightShadows.Soft:LightShadows.Hard;
        if(qualityLabel!=null)qualityLabel.text="Quality: "+new[]{"Standard","High","Ultra"}[quality]+"  (click to change)";
        PlayerPrefs.SetInt("Boxman.GraphicsQuality",quality);PlayerPrefs.SetInt("Boxman.FarShadows",farShadows?1:0);PlayerPrefs.SetInt("Boxman.SunRays",rays?1:0);PlayerPrefs.SetInt("Boxman.SoftShadows",soft?1:0);
    }
    private void LateUpdate()
    {
        if(raysMaterial==null)return;float strength=0;var cam=Camera.main;var sun=RenderSettings.sun;
        if(rays&&cam!=null&&sun!=null&&CourierGameFlow.Instance.IsPlaying)
        {var direction=-sun.transform.forward;var screen=cam.WorldToViewportPoint(cam.transform.position+direction*1000);raysMaterial.SetVector("_Sun",new Vector4(screen.x,screen.y,0,0));bool occluded=false;
            foreach(var hit in Physics.RaycastAll(cam.transform.position,direction,1000,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {var renderer=hit.collider.GetComponent<Renderer>();if(renderer!=null&&renderer.enabled&&renderer.gameObject.activeInHierarchy){occluded=true;break;}}
            if(screen.z>0&&!occluded)strength=Mathf.InverseLerp(.82f,.995f,Vector3.Dot(cam.transform.forward,direction));}
        raysMaterial.SetFloat("_Strength",strength);
    }
    private void OnDestroy(){if(QualitySettings.renderPipeline==runtime)QualitySettings.renderPipeline=original;if(runtime!=null)Destroy(runtime);if(raysMaterial!=null)Destroy(raysMaterial);}
}

