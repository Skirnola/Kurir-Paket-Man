using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class CourierSession : MonoBehaviour
{
    public static CourierSession Instance { get; private set; }
    private void OnEnable() { Instance = this; }
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite paper;
    private GameObject panel;
    private TextMeshProUGUI heading, message, timer, notification;
    private Button accept, decline;
    private bool active, offer, ended;
    private float noticeTime;
    public float RemainingSeconds { get; private set; }
    public bool BlocksMovement => offer || ended;
    public bool OfferOpen => offer;
    public bool IsGameOver => ended;
    private CourierDeliveryGame Game => GetComponent<CourierDeliveryGame>();
    private CourierController Player => FindAnyObjectByType<CourierController>();
    private readonly string[] lines = {
        "Mas, boleh titip paket ini ke teman saya?", "Tolong antar paket ini, ya. Penerimanya sudah menunggu.",
        "Ada pesanan untuk pelanggan di seberang kota. Bisa bantu?", "Paket kecil ini penting banget. Tolong dijaga, ya!",
        "Katanya kamu kurir paling cepat di sini. Mau ambil pesanan ini?", "Bisa antar kotak ini sebelum tokonya tutup?",
        "Ini hadiah untuk sahabat saya. Jangan sampai tertukar, ya.", "Saya harus jaga toko. Boleh bantu antar paket ini?",
        "Alamatnya sudah tertera di paket. Tinggal ikuti penandanya.", "Hati-hati saat berayun, barangnya mudah pecah!",
        "Pelanggan saya menunggu kiriman ini. Bisa diantar sekarang?", "Ada titipan untuk tetangga di blok sebelah.",
        "Boleh bantu kirim dokumen ini? Jangan sampai basah, ya.", "Kotaknya ringan, kok. Mau terima pengiriman ini?",
        "Saya dengar kamu jago cari jalan pintas. Antar ini, dong!", "Penerimanya ada di depan gedung. Terima kasih, ya!",
        "Ini pesanan terakhir hari ini. Bisa bantu selesaikan?", "Paketnya sudah siap. Kamu tinggal mengantarnya.",
        "Teman saya lupa membawa barang ini. Tolong susulkan, ya.", "Ada hadiah ulang tahun di dalamnya. Antar dengan hati-hati!",
        "Bisa bantu kirim suku cadang ini ke pelanggan?", "Jangan khawatir, paket ini tidak berat. Siap berangkat?",
        "Mau ambil tugas antar yang satu ini?", "Terima kasih sudah mampir. Ada paket yang perlu dikirim.",
        "Pesanannya sudah dibayar. Cukup serahkan ke penerimanya.", "Boleh titip oleh-oleh ini ke keluarga saya?",
        "Paket ini sudah ditunggu dari pagi. Bantu antar, yuk!", "Lihat penanda tujuan untuk alamat pengirimannya.",
        "Barangnya aman di dalam kotak. Tetap hati-hati di jalan!", "Kamu kelihatan sedang luang. Bisa antar paket ini?",
        "Jangan sampai paketnya tertinggal di atap, ya!", "Selamat bertugas! Mau menerima pengiriman ini?" };
    private int lastDialogue = -1;
    private RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;return r;
    }
    private TextMeshProUGUI Text(string name,Transform parent,Vector2 position,Vector2 size,int fontSize)
    {
        var t=Rect(name,parent,position,size).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=fontSize;t.color=new Color32(25,32,59,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;
    }
    private Button Button(string name,Vector2 position)
    {
        var r=Rect(name,panel.transform,position,new Vector2(260,72));var image=r.gameObject.AddComponent<Image>();image.color=new Color(1,.68f,.3f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
        var label=Text(name+" Label",r,Vector2.zero,new Vector2(250,65),32);label.text=name;
        r.gameObject.AddComponent<CourierButtonFeedback>();return b;
    }
    private void Awake()
    {
        Instance=this;
        var canvas=GameObject.Find("Courier UI Canvas").transform;
        var root=Rect("Session UI",canvas,Vector2.zero,new Vector2(1920,1080));
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        timer=Text("Session Timer",root,new Vector2(0,470),new Vector2(280,65),42);timer.color=Color.white;timer.outlineWidth=.15f;timer.outlineColor=Color.black;
        notification=Text("Delivery Duration Notification",root,new Vector2(0,340),new Vector2(850,100),36);notification.color=Color.white;notification.outlineWidth=.16f;notification.outlineColor=Color.black;
        timer.rectTransform.anchorMin=timer.rectTransform.anchorMax=new Vector2(.5f,1);timer.rectTransform.anchoredPosition=new Vector2(0,-70);
        notification.rectTransform.anchorMin=notification.rectTransform.anchorMax=new Vector2(.5f,1);notification.rectTransform.anchoredPosition=new Vector2(0,-200);
        panel=Rect("Parcel Dialogue",root,Vector2.zero,new Vector2(800,440)).gameObject;
        var bg=panel.AddComponent<Image>();bg.sprite=paper;bg.color=Color.white;
        heading=Text("Dialogue Heading",panel.transform,new Vector2(0,130),new Vector2(650,65),42);
        message=Text("Dialogue Message",panel.transform,new Vector2(0,15),new Vector2(640,145),34);
        accept=Button("Terima [E]",new Vector2(-155,-125));decline=Button("Tolak [Q]",new Vector2(155,-125));
        accept.onClick.AddListener(()=>{if(ended)CourierGameFlow.Instance.StartGame();else AcceptOffer();});
        decline.onClick.AddListener(()=>{if(ended)CourierGameFlow.Instance.ReturnToMenu();else DeclineOffer();});
        panel.SetActive(false);timer.gameObject.SetActive(false);
    }
    public void StartSession(){ ResetSession();RemainingSeconds=300;active=true;timer.gameObject.SetActive(true); }
    public void ResetSession(){ CourierPresentation.Instance?.HideGameOver(); active=offer=ended=false;if(panel!=null)panel.SetActive(false);if(timer!=null)timer.gameObject.SetActive(false);if(notification!=null)notification.text="";noticeTime=0; }
    public void ShowOffer()
    {
        if(ended||offer)return;offer=true;Player.CancelSwingUntilRelease();Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        heading.text=new[]{"Raka", "Adi", "Dimas", "Bima", "Arif", "Bayu"}[Random.Range(0,6)]+" - Titip paket";int next=Random.Range(0,lines.Length-1);if(next>=lastDialogue&&lastDialogue>=0)next++;lastDialogue=next;message.text=lines[next];
        accept.GetComponentInChildren<TextMeshProUGUI>().text="Terima [E]";decline.GetComponentInChildren<TextMeshProUGUI>().text="Tolak [Q]";panel.SetActive(true);
    }
    private void CloseOffer(){offer=false;panel.SetActive(false);Time.timeScale=1;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
    public void AcceptOffer(){if(!offer)return;CloseOffer();Game.AcceptParcel();}
    public void DeclineOffer(){if(!offer)return;CloseOffer();Game.DeclineParcel();}
    public void NotifyDelivery(float seconds,int points){notification.text=$"Terkirim dalam {seconds:0.0} detik   +{points} PTS";noticeTime=4;}
    public void EndSession()
    {
        if(!active)return;active=false;offer=false;ended=true;RemainingSeconds=0;notification.text="";noticeTime=0;int points=Game.Points;Game.StopDeliveries();Player.CancelSwingUntilRelease();Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        timer.gameObject.SetActive(false);
        CourierProgress.Record(points);
        CourierPresentation.Instance.ShowGameOver(points);

    }
    private void Update()
    {
        if(offer){if(Keyboard.current?.eKey.wasPressedThisFrame==true)AcceptOffer();else if(Keyboard.current?.qKey.wasPressedThisFrame==true)DeclineOffer();}
        else if(ended){if(Keyboard.current?.rKey.wasPressedThisFrame==true)CourierGameFlow.Instance.StartGame();else if(Keyboard.current?.mKey.wasPressedThisFrame==true)CourierGameFlow.Instance.ReturnToMenu();}
        if(active&&CourierGameFlow.Instance.IsPlaying){RemainingSeconds=Mathf.Max(0,RemainingSeconds-Time.deltaTime);if(RemainingSeconds<=0)EndSession();}
        int seconds=Mathf.CeilToInt(RemainingSeconds);timer.text=$"{seconds/60:00}:{seconds%60:00}";
        if(noticeTime>0){noticeTime-=Time.unscaledDeltaTime;if(noticeTime<=0)notification.text="";}
    }
    private void OnDestroy(){if(Instance==this)Instance=null;}
}
