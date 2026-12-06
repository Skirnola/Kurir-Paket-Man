using UnityEngine;
using System.Collections.Generic;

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
    private bool swungSinceGround;
    private bool carryBound;
    private Mesh backMesh;
    private readonly List<Vector3> backVertices = new List<Vector3>();
    private float rollDuration = .7f;
    private Quaternion rollFacing;
    private bool grounded;
    private float groundHeight;
    private Vector3 visualRestPosition;
    private float groundOffset;
    public Animator ModelAnimator => animator;
    public Transform CarrySocket => carrySocket;
    public void ResetLocomotion()
    {
        swungSinceGround = false;
        wasGrounded = true;
        actionUntil = 0f;
        current = "Idle";
        animator.Play("Idle", 0, 0f);
    }
    private void Awake() { if (visual != null) visualRestPosition = visual.localPosition; foreach (var clip in animator.runtimeAnimatorController.animationClips) if (clip.name == "CourierLandingRoll") rollDuration = clip.length; }

    public void PlayAction(string state, float duration)
    {
        actionUntil = Time.time + duration;
        if (courier != null) courier.LockForAction(duration);
        Play(state, .1f);
    }
    private void Play(string state, float blend = .22f)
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
        bool ground = velocity.y < 1f && Physics.SphereCast(transform.position, .34f, Vector3.down, out hit, .85f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .65f;
        grounded = ground;
        if (ground) groundHeight = hit.point.y;
        if (current == "Roll" && Time.time < actionUntil) visual.rotation = rollFacing;
        else if (horizontal.sqrMagnitude > .2f)
            visual.rotation = Quaternion.Slerp(visual.rotation, Quaternion.LookRotation(horizontal), Time.deltaTime * 12f);
        if (courier.IsSwinging) { swungSinceGround = true; Play("Swing", .22f); wasGrounded = false; return; }
        if (Time.time < actionUntil) { wasGrounded = ground; return; }
        if (ground && !wasGrounded && velocity.y < 1f)
        {
            rollFacing = horizontal.sqrMagnitude > .25f ? Quaternion.LookRotation(horizontal) : visual.rotation;
            actionUntil = Time.time + (swungSinceGround ? Mathf.Max(.2f, rollDuration - .12f) : .28f);
            Play(swungSinceGround ? "Roll" : "Land", .18f);
            swungSinceGround = false;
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
            if (grounded && !courier.IsSwinging && current != "Roll")
            {
                var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (left != null && right != null)
                    targetOffset = Mathf.Clamp(groundOffset + groundHeight + .08f - Mathf.Min(left.position.y, right.position.y), -.35f, .12f);
            }
            if (grounded && current == "Roll")
            {
                float low = Mathf.Min(animator.GetBoneTransform(HumanBodyBones.Head).position.y - .12f,
                    animator.GetBoneTransform(HumanBodyBones.Hips).position.y - .15f);
                low = Mathf.Min(low, Mathf.Min(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
                    animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - .08f);
                targetOffset = Mathf.Clamp(groundOffset + groundHeight - low, -1.2f, .12f);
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
            if (!carryBound) { carrySocket.SetParent(chest, true); carryBound = true; }
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var torsoUp = (chest.position - hips.position).normalized;
            var torsoRight = (right.position - left.position).normalized;
            var torsoForward = Vector3.Cross(torsoRight, torsoUp).normalized;
            float back = -.12f;
            var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null)
            {
                if (backMesh == null) backMesh = new Mesh();
                skin.BakeMesh(backMesh); backMesh.GetVertices(backVertices);
                float minimum = float.PositiveInfinity;
                foreach (var vertex in backVertices)
                {
                    var relative = skin.transform.TransformPoint(vertex) - chest.position;
                    if (Mathf.Abs(Vector3.Dot(relative, torsoRight)) < .16f && Mathf.Abs(Vector3.Dot(relative, torsoUp) + .12f) < .13f)
                        minimum = Mathf.Min(minimum, Vector3.Dot(relative, torsoForward));
                }
                if (!float.IsInfinity(minimum)) back = Mathf.Clamp(minimum, -.35f, -.03f);
            }
            carrySocket.position = chest.position + torsoForward * (back + .005f) - torsoUp * .12f;
            carrySocket.rotation = Quaternion.LookRotation(torsoForward, torsoUp);
        }
    }
    private void OnDestroy() { if (backMesh != null) Destroy(backMesh); }
}
