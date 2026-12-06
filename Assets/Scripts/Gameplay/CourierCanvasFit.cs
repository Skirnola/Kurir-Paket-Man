using UnityEngine;
[ExecuteAlways]
public sealed class CourierCanvasFit : MonoBehaviour
{
    private void LateUpdate()
    {
        var rect = transform as RectTransform;
        var parent = transform.parent as RectTransform;
        if (rect == null || parent == null) return;
        float fit = Mathf.Min(parent.rect.width / 1920f, parent.rect.height / 1080f);
        var scale = Vector3.one * Mathf.Max(.01f, fit);
        if ((rect.localScale - scale).sqrMagnitude > .000001f) rect.localScale = scale;
    }
}
