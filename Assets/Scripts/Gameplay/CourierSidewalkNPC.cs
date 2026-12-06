using UnityEngine;

public sealed class CourierSidewalkNPC : MonoBehaviour
{
    [SerializeField] private Vector3 blockCenter;
    [SerializeField] private float halfWidth = 39f;
    [SerializeField] private float walkSpeed = 1.35f;
    [SerializeField] private Animator animator;
    [SerializeField] private float initialAlong = -1f;
    private Renderer[] modelRenderers;
    private Transform player;
    private float visibilityCheck;
    private bool nearby = true;
    private float along;
    private float direction;
    private float stopUntil;
    private float decisionAt;
    private string state;
    public Vector3 BlockCenter => blockCenter;
    public bool IsOnSidewalk
    {
        get
        {
            var p = transform.position - blockCenter;
            return Mathf.Abs(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) - halfWidth) < .4f;
        }
    }
    private void Start()
    {
        modelRenderers = GetComponentsInChildren<Renderer>();
        player = CourierGameFlow.Instance != null ? FindAnyObjectByType<CourierController>()?.transform : null;
        along = initialAlong >= 0f ? initialAlong : Random.Range(0f, halfWidth * 8f);
        for (int i = 0; i < 40; i++)
        {
            Vector3 p = Point(along);
            if (!Physics.CheckCapsule(p + Vector3.up * .4f, p + Vector3.up * 1.4f, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) break;
            along += 2f;
        }
        direction = Random.value > .5f ? 1f : -1f;
        decisionAt = Time.time + Random.Range(5f, 12f);
        transform.position = Point(along);
        SetAnimation("Walk");
    }
    private Vector3 Point(float d)
    {
        float edge = halfWidth * 2f;
        d = Mathf.Repeat(d, edge * 4f);
        Vector3 p;
        if (d < edge) p = new Vector3(-halfWidth + d, 0, -halfWidth);
        else if (d < edge * 2) p = new Vector3(halfWidth, 0, -halfWidth + d - edge);
        else if (d < edge * 3) p = new Vector3(halfWidth - (d - edge * 2), 0, halfWidth);
        else p = new Vector3(-halfWidth, 0, halfWidth - (d - edge * 3));
        return blockCenter + p + Vector3.up * .045f;
    }
    private void SetAnimation(string next)
    {
        if (state == next || animator == null) return;
        state = next;
        animator.CrossFadeInFixedTime(next, .2f);
    }
    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (player != null && Time.time > visibilityCheck)
        {
            visibilityCheck = Time.time + .5f;
            nearby = (player.position - transform.position).sqrMagnitude < 150f * 150f;
            foreach (var r in modelRenderers) r.enabled = nearby;
            if (animator != null) animator.enabled = nearby;
        }
        if (!nearby) return;
        if (Time.time < stopUntil) { SetAnimation("Idle"); return; }
        if (Time.time > decisionAt)
        {
            decisionAt = Time.time + Random.Range(7f, 18f);
            if (Random.value < .3f) { direction *= -1; stopUntil = Time.time + Random.Range(.6f, 2f); return; }
        }
        float nextAlong = along + direction * walkSpeed * Time.deltaTime;
        Vector3 next = Point(nextAlong);
        var delta = next - transform.position;
        bool blocked = Physics.CheckCapsule(next + Vector3.up * .4f, next + Vector3.up * 1.4f, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (blocked) { direction *= -1; stopUntil = Time.time + .8f; return; }
        along = nextAlong;
        if (delta.sqrMagnitude > .000001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 8f);
        transform.position = next;
        SetAnimation("Walk");
    }
}
