using UnityEngine;

public sealed class CourierCharacterAnimation : MonoBehaviour
{
    [SerializeField] private CourierController courier;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform carrySocket;
    private string current;
    private float actionUntil;
    private bool wasGrounded;
    private float idleTime;
    public Animator ModelAnimator => animator;
    public Transform CarrySocket => carrySocket;

    public void PlayAction(string state, float duration)
    {
        actionUntil = Time.time + duration;
        if (courier != null) courier.LockForAction(duration);
        Play(state, .1f);
    }
    private void Play(string state, float blend = .15f)
    {
        if (animator == null || current == state) return;
        if (!animator.HasState(0, Animator.StringToHash(state))) return;
        animator.CrossFadeInFixedTime(state, blend);
        current = state;
    }
    private void Update()
    {
        if (courier == null || animator == null || Time.timeScale == 0f) return;
        Vector3 velocity = courier.Velocity;
        Vector3 horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
        bool ground = velocity.y < 1f && Physics.SphereCast(transform.position, .34f, Vector3.down, out var hit, .59f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .65f;
        if (horizontal.sqrMagnitude > .2f)
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(horizontal), Time.deltaTime * 12f);
        if (Time.time < actionUntil) { wasGrounded = ground; return; }
        if (courier.IsSwinging) Play("Swing", .12f);
        else if (ground && !wasGrounded && velocity.y < 1f)
        {
            actionUntil = Time.time + .2f;
            Play("Land", .06f);
        }
        else if (!ground) Play(velocity.y > .6f ? "Jump" : "Fall");
        else if (horizontal.magnitude > 12f) Play("Sprint");
        else if (horizontal.magnitude > 5f) Play("Run");
        else if (horizontal.magnitude > .4f) Play("Walk");
        else
        {
            idleTime += Time.deltaTime;
            Play("Idle", .2f);
        }
        if (horizontal.magnitude > .4f) idleTime = 0f;
        wasGrounded = ground;
    }
    private void LateUpdate()
    {
        if (carrySocket == null || animator == null || visual == null || !animator.isHuman) return;
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
        if (chest != null)
        {
            carrySocket.position = chest.position - visual.forward * .38f + Vector3.up * .04f;
            carrySocket.rotation = visual.rotation;
        }
    }
}
