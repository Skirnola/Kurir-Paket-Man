using UnityEngine;

[DefaultExecutionOrder(50)]
public sealed class CourierCharacterAnimation : MonoBehaviour
{
    [SerializeField] private CourierController courier;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform visual;
    [SerializeField] private Transform carrySocket;
    [SerializeField] private Transform ropeSocket;
    private string current;
    private float actionUntil;
    private bool wasGrounded;
    private float idleTime;
    private bool grounded;
    private float groundHeight;
    private Vector3 visualRestPosition;
    private float groundOffset;
    public Animator ModelAnimator => animator;
    public Transform CarrySocket => carrySocket;
    private void Awake() { if (visual != null) visualRestPosition = visual.localPosition; }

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
        RaycastHit hit = default;
        bool ground = velocity.y < 1f && Physics.SphereCast(transform.position, .34f, Vector3.down, out hit, .59f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .65f;
        grounded = ground;
        if (ground) groundHeight = hit.point.y;
        if (horizontal.sqrMagnitude > .2f)
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(horizontal), Time.deltaTime * 12f);
        if (courier.IsSwinging) { Play("Swing", .12f); wasGrounded = false; return; }
        if (Time.time < actionUntil) { wasGrounded = ground; return; }
        if (ground && !wasGrounded && velocity.y < 1f)
        {
            actionUntil = Time.time + .28f;
            Play("Land", .12f);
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
        if (visual != null && animator != null && animator.isHuman)
        {
            float targetOffset = 0f;
            if (grounded && !courier.IsSwinging)
            {
                var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (left != null && right != null)
                    targetOffset = Mathf.Clamp(groundOffset + groundHeight + .08f - Mathf.Min(left.position.y, right.position.y), -.35f, .12f);
            }
            groundOffset = Mathf.Lerp(groundOffset, targetOffset, 1f - Mathf.Exp(-25f * Time.deltaTime));
            visual.localPosition = visualRestPosition + Vector3.up * groundOffset;
        }
        if (ropeSocket != null && animator != null && animator.isHuman)
        {
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var arm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (hand != null && arm != null) ropeSocket.position = hand.position + (hand.position - arm.position).normalized * .08f;
        }
        if (carrySocket == null || animator == null || visual == null || !animator.isHuman) return;
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
        if (chest != null)
        {
            carrySocket.position = chest.position - visual.forward * .38f + Vector3.up * .04f;
            carrySocket.rotation = visual.rotation;
        }
    }
}
