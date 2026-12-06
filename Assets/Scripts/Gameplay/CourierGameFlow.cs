using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public sealed class CourierGameFlow : MonoBehaviour
{
    public static CourierGameFlow Instance { get; private set; }
    private void OnEnable() { Instance = this; }
    public enum GameState { Menu, Playing, Paused }
    [SerializeField] private CourierController courier;
    [SerializeField] private CourierDeliveryGame deliveries;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject menuBackdrop;
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private GameObject hud;
    [SerializeField] private GameObject settings;
    [SerializeField] private RectTransform hudRect;
    [SerializeField] private RawImage pauseBackground;
    [SerializeField] private Material blurMaterial;
    [SerializeField] private TextMeshProUGUI missionText;
    [SerializeField] private TextMeshProUGUI pauseMissionText;
    [SerializeField] private TextMeshProUGUI pointsText;
    [SerializeField] private TextMeshProUGUI interactionText;
    [SerializeField] private TextMeshProUGUI markerText;
    [SerializeField] private TextMeshProUGUI reticle;
    [SerializeField] private RectTransform objectiveMarker;
    [SerializeField] private Button playButton, settingsButton, quitButton, resumeButton, pauseSettingsButton, exitButton, settingsBackButton;
    [SerializeField] private Slider volumeSlider, sensitivitySlider;
    private RenderTexture blurA, blurB;
    private Texture2D snapshot;
    private bool endScreenCapture;
    public void ShowGameOverBlur(){endScreenCapture=true;Pause();}
    private GameState state;
    public bool IsPlaying => state == GameState.Playing && !settings.activeSelf && !(CourierSession.Instance?.BlocksMovement ?? false);
    public GameState State => state;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 0f;
    }
    private void Start()
    {
        playButton.onClick.AddListener(StartGame);
        settingsButton.onClick.AddListener(ShowSettings);
        pauseSettingsButton.onClick.AddListener(ShowSettings);
        quitButton.onClick.AddListener(Quit);
        resumeButton.onClick.AddListener(Resume);
        exitButton.onClick.AddListener(ReturnToMenu);
        settingsBackButton.onClick.AddListener(HideSettings);
        volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        sensitivitySlider.SetValueWithoutNotify(courier.LookSensitivity);
        volumeSlider.onValueChanged.AddListener(v => AudioListener.volume = v);
        sensitivitySlider.onValueChanged.AddListener(v => courier.LookSensitivity = v);
        ReturnToMenu();
    }
    public void StartGame()
    {
        endScreenCapture=false;
        state = GameState.Playing;
        Time.timeScale = 1f;
        mainMenu.SetActive(false);
        menuBackdrop.SetActive(false);
        pauseMenu.SetActive(false);
        settings.SetActive(false);
        hud.SetActive(true);
        courier.ResetPosition();
        courier.GetComponent<CourierCharacterAnimation>().ResetLocomotion();
        foreach (var popup in hud.GetComponentsInChildren<CourierPointsPopup>(true)) Destroy(popup.gameObject);
        CourierSession.Instance?.StartSession();
        deliveries.StartDeliveries();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ReleaseBlur();
    }
    public void ReturnToMenu()
    {
        CourierSession.Instance?.ResetSession();
        endScreenCapture=false;
        state = GameState.Menu;
        deliveries.StopDeliveries();
        Time.timeScale = 0f;
        mainMenu.SetActive(true);
        menuBackdrop.SetActive(true);
        pauseMenu.SetActive(false);
        settings.SetActive(false);
        hud.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ReleaseBlur();
    }
    public void Pause()
    {
        if (state != GameState.Playing) return;
        state = GameState.Paused;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        hud.SetActive(false);
        StartCoroutine(CapturePause());
    }
    private IEnumerator CapturePause()
    {
        yield return new WaitForEndOfFrame();
        if (state != GameState.Paused) yield break;
        ReleaseBlur();
        snapshot = ScreenCapture.CaptureScreenshotAsTexture();
        int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
        blurA = new RenderTexture(width, height, 0) { name = "Paused Gameplay Blur A" };
        blurB = new RenderTexture(width, height, 0) { name = "Paused Gameplay Blur B" };
        Graphics.Blit(snapshot, blurA);
        pauseBackground.texture = blurA;
        pauseBackground.gameObject.SetActive(true);
        pauseMissionText.text = missionText.text;
        hud.SetActive(false);
        pauseMenu.SetActive(!endScreenCapture);
        float elapsed = 0f;
        while (elapsed < .18f && state == GameState.Paused)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = Mathf.SmoothStep(0f, 1.15f, Mathf.Clamp01(elapsed / .18f));
            Graphics.Blit(snapshot, blurA);
            blurMaterial.SetVector("_Direction", new Vector4(amount / width, 0, 0, 0));
            Graphics.Blit(blurA, blurB, blurMaterial);
            blurMaterial.SetVector("_Direction", new Vector4(0, amount / height, 0, 0));
            Graphics.Blit(blurB, blurA, blurMaterial);
            yield return null;
        }
    }
    public void Resume()
    {
        if (state != GameState.Paused) return;
        endScreenCapture=false;
        state = GameState.Playing;
        settings.SetActive(false);
        pauseMenu.SetActive(false);
        hud.SetActive(true);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ReleaseBlur();
    }
    private void ShowSettings() { settings.SetActive(true); }
    private void HideSettings() { settings.SetActive(false); }
    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void Update()
    {
        if (CourierSession.Instance?.BlocksMovement == true) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.startButton.wasPressedThisFrame == true)
        {
            if (settings.activeSelf) HideSettings();
            else if (state == GameState.Playing) Pause();
            else if (state == GameState.Paused) Resume();
        }
        if (!IsPlaying)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        if (!deliveries.Started) return;
        float distance = deliveries.ObjectiveDistance;
        string verb = deliveries.IsCarrying ? "Deliver The Box" : "Collect The Box";
        string place = deliveries.ObjectiveOnRoof ? "Rooftop pickup" : deliveries.IsCarrying ? "Building entrance" : "Sidewalk pickup";
        missionText.text = $"<b>{verb}</b>\n<size=80%>{place}\n{distance:0} m away</size>";
        pointsText.text = $"{deliveries.Points} PTS";
        interactionText.text = "";
        markerText.text = $"{(deliveries.IsCarrying ? "DELIVER" : "PARCEL")}  {distance:0} m";
        reticle.color = courier.IsSwinging ? new Color(1f, .65f, .15f) : courier.HasSwingTarget ? new Color(.4f, 1f, .9f) : Color.white;
        Vector3 viewport = gameCamera.WorldToViewportPoint(deliveries.ObjectivePosition + Vector3.up * 2.4f);
        Vector2 direction = new Vector2(viewport.x - .5f, viewport.y - .5f);
        bool outside = viewport.z <= 0f || viewport.x < .07f || viewport.x > .93f || viewport.y < .1f || viewport.y > .9f;
        Vector2 screen;
        if (outside)
        {
            if (viewport.z < 0) direction = -direction;
            if (direction.sqrMagnitude < .001f) direction = Vector2.right;
            direction.Normalize();
            float extent = Mathf.Min((Screen.width * .5f - 145f) / Mathf.Max(.001f, Mathf.Abs(direction.x)), (Screen.height * .5f - 100f) / Mathf.Max(.001f, Mathf.Abs(direction.y)));
            screen = new Vector2(Screen.width * .5f, Screen.height * .5f) + direction * extent;
        }
        else screen = new Vector2(viewport.x * Screen.width, viewport.y * Screen.height);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRect, screen, null, out var local);
        var centerOffset = new Vector2(hudRect.rect.width * (.5f - hudRect.pivot.x), hudRect.rect.height * (.5f - hudRect.pivot.y));
        objectiveMarker.anchoredPosition = local - centerOffset;
    }
    public void ShowPointAward(int points)
    {
        var go = new GameObject("Floating Delivery Points", typeof(RectTransform));
        go.transform.SetParent(hudRect, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(600, 120);
        rect.anchoredPosition = new Vector2(0, 100);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = pointsText.font;
        label.text = $"+{points} PTS";
        label.fontSize = 72;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, .65f, .12f);
        label.outlineColor = new Color(.1f, .1f, .15f);
        label.outlineWidth = .16f;
        label.raycastTarget = false;
        go.AddComponent<CourierPointsPopup>();
    }
    private void ReleaseBlur()
    {
        if (pauseBackground != null) { pauseBackground.texture = null; pauseBackground.gameObject.SetActive(false); }
        if (blurA != null) { blurA.Release(); Destroy(blurA); blurA = null; }
        if (blurB != null) { blurB.Release(); Destroy(blurB); blurB = null; }
        if (snapshot != null) { Destroy(snapshot); snapshot = null; }
    }
    private void OnDestroy()
    {
        ReleaseBlur();
        if (Instance == this) { Instance = null; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}

public sealed class CourierPointsPopup : MonoBehaviour
{
    private float age;
    private TextMeshProUGUI label;
    private RectTransform rect;
    private void Awake() { label = GetComponent<TextMeshProUGUI>(); rect = GetComponent<RectTransform>(); }
    private void Update()
    {
        if (CourierSession.Instance?.BlocksMovement == true) return;
        age += Time.deltaTime;
        rect.anchoredPosition += Vector2.up * Time.deltaTime * 65f;
        var color = label.color;
        color.a = 1f - Mathf.Clamp01((age - .6f) / 1.2f);
        label.color = color;
        rect.localScale = Vector3.one * (1f + .15f * Mathf.Exp(-age * 5f));
        if (age > 1.8f) Destroy(gameObject);
    }
}
