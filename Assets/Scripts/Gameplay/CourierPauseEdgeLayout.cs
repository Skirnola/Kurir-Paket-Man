using UnityEngine;

public sealed class CourierPauseEdgeLayout : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    private RectTransform rect;
    private readonly Vector3[] corners = new Vector3[4];
    private void Awake() { rect = (RectTransform)transform; }
    private void LateUpdate()
    {
        if (canvasRect == null) return;
        canvasRect.GetWorldCorners(corners);
        var parent = (RectTransform)rect.parent;
        Vector2 top = parent.InverseTransformPoint(corners[1]);
        Vector2 bottom = parent.InverseTransformPoint(corners[0]);
        rect.anchoredPosition = top;
        rect.sizeDelta = new Vector2(605f, top.y - bottom.y);
    }
}
