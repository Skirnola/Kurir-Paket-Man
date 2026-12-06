using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class CourierButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [SerializeField] private RectTransform visualRoot;
    [SerializeField] private Image paper;
    [SerializeField] private bool orangeOnHover;
    [SerializeField] private Sprite idleArtwork, hoverArtwork;
    [SerializeField] private Graphic normalLabel;
    public void SetArtwork(Image target, Sprite idle, Sprite hover, Graphic label) { paper=target;idleArtwork=idle;hoverArtwork=hover;normalLabel=label;orangeOnHover=true; }
    private bool hovered, pressed, selected;
    private float submitUntil;
    private Vector3 restScale;
    private Vector2 restPosition;
    private Button button;
    private static readonly Color Orange = new Color(1f, .64f, .27f);
    private void Awake() { button = GetComponent<Button>(); if (visualRoot == null) visualRoot = transform as RectTransform; restScale = visualRoot.localScale; restPosition = visualRoot.anchoredPosition; }
    private void OnEnable() { hovered = pressed = selected = false; }
    private void OnDisable() { if (visualRoot == null) return; visualRoot.localScale = restScale == Vector3.zero ? Vector3.one : restScale; visualRoot.anchoredPosition = restPosition; if (paper != null) paper.color = Color.white; }
    private void Update()
    {
        bool focus = button.interactable && (hovered || selected);
        bool down = button.interactable && (pressed || Time.unscaledTime < submitUntil);
        float scale = down ? .95f : focus ? 1.055f : 1f;
        float blend = 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime);
        visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, restScale * scale, blend);
        visualRoot.anchoredPosition = Vector2.Lerp(visualRoot.anchoredPosition, restPosition + Vector2.up * (down ? -3f : focus ? 6f : 0f), blend);
        if (paper != null && idleArtwork != null)
        {
            paper.sprite = focus && hoverArtwork != null ? hoverArtwork : idleArtwork;
            if (normalLabel != null) normalLabel.enabled = !(focus && hoverArtwork != null);
        }
        if (paper != null && hoverArtwork != null) paper.color=Color.white;
        else if (paper != null && orangeOnHover) paper.color = Color.Lerp(paper.color, focus || down ? Orange : Color.white, blend);
    }
    public void OnPointerEnter(PointerEventData e) { if (!hovered) CourierAudio.Instance?.PlayHover(); hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = pressed = false; }
    public void OnPointerDown(PointerEventData e) { if(e.button == PointerEventData.InputButton.Left) { pressed = true; CourierAudio.Instance?.PlayClick(); } }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    public void OnSelect(BaseEventData e) { selected = e is AxisEventData; }
    public void OnDeselect(BaseEventData e) { selected = false; }
    public void OnSubmit(BaseEventData e) { submitUntil = Time.unscaledTime + .12f; CourierAudio.Instance?.PlayClick(); }
}
