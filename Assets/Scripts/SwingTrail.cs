using System.Collections.Generic;
using UnityEngine;

public sealed class SwingTrail : MonoBehaviour
{
    [SerializeField] private CourierRopePhysics ropePhysics;
    [SerializeField] private Rigidbody body;
    [SerializeField] private TrailRenderer[] trails;

    [SerializeField] private float swingMinSpeed = 3f;  // batas kecepatan saat berayun
    [SerializeField] private float airMinSpeed = 2f;    // batas kecepatan saat melayang
    [SerializeField] private float groundMinSpeed = 10f;
    [SerializeField] private float teleportDistance = 4f;

    private bool airTrail;   // true sejak berayun sampai mendarat
    private Vector3 lastPosition;

    private void Reset()
    {
        ropePhysics = GetComponent<CourierRopePhysics>();
        body = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (ropePhysics == null) ropePhysics = GetComponent<CourierRopePhysics>();
        if (body == null) body = GetComponent<Rigidbody>();
        AddBodyPartTrails();
        lastPosition = transform.position;
        SetEmitting(false);
    }

    private void LateUpdate()
    {
        // Saat reset (tombol R atau jatuh), hapus trail
        if (Vector3.Distance(transform.position, lastPosition) > teleportDistance)
        {
            airTrail = false;
            foreach (var trail in trails)
                if (trail != null) trail.Clear();
        }
        lastPosition = transform.position;

        bool swinging = ropePhysics != null && ropePhysics.IsVisible;

        var grounded = IsGrounded();
        if (swinging) airTrail = true;
        else if (grounded) airTrail = false;

        float minSpeed = swinging ? swingMinSpeed : (grounded ? groundMinSpeed : airMinSpeed);
        bool fast = body.linearVelocity.magnitude >= minSpeed;

        SetEmitting(fast && (swinging || airTrail || grounded));
    }

    private bool IsGrounded()
    {
        return body.linearVelocity.y <= 1f
            && Physics.SphereCast(body.position, 0.34f, Vector3.down, out var hit, 0.85f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.normal.y > 0.65f;
    }

    private void SetEmitting(bool value)
    {
        foreach (var trail in trails)
            if (trail != null) trail.emitting = value;
    }

    private void AddBodyPartTrails()
    {
        if (trails == null) trails = System.Array.Empty<TrailRenderer>();
        var animator = GetComponentInChildren<Animator>(true);
        if (animator == null || !animator.isHuman) return;

        var source = System.Array.Find(trails, trail => trail != null);
        var allTrails = new List<TrailRenderer>(trails);
        AddBoneTrail(animator, HumanBodyBones.LeftHand, "Speed Trail Left Hand", Vector3.zero, source, allTrails);
        AddBoneTrail(animator, HumanBodyBones.RightHand, "Speed Trail Right Hand", Vector3.zero, source, allTrails);
        AddBoneTrail(animator, HumanBodyBones.LeftFoot, "Speed Trail Left Foot", Vector3.zero, source, allTrails);
        AddBoneTrail(animator, HumanBodyBones.RightFoot, "Speed Trail Right Foot", Vector3.zero, source, allTrails);

        var torso = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (torso == null) torso = animator.GetBoneTransform(HumanBodyBones.Spine);
        AddBoneTrail(torso, "Speed Trail Back", Vector3.back * .18f, source, allTrails);
        trails = allTrails.ToArray();
    }

    private static void AddBoneTrail(Animator animator, HumanBodyBones bone, string trailName,
        Vector3 localOffset, TrailRenderer source, List<TrailRenderer> allTrails)
    {
        AddBoneTrail(animator.GetBoneTransform(bone), trailName, localOffset, source, allTrails);
    }

    private static void AddBoneTrail(Transform bone, string trailName, Vector3 localOffset,
        TrailRenderer source, List<TrailRenderer> allTrails)
    {
        if (bone == null) return;

        var trailObject = new GameObject(trailName);
        trailObject.transform.SetParent(bone, false);
        trailObject.transform.localPosition = localOffset;
        var trail = trailObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = source != null ? source.sharedMaterial : null;
        trail.time = source != null ? Mathf.Min(source.time, .32f) : .28f;
        trail.widthMultiplier = .12f;
        trail.widthCurve = source != null ? source.widthCurve : AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        if (source != null) trail.colorGradient = source.colorGradient;
        trail.minVertexDistance = .045f;
        trail.numCornerVertices = 4;
        trail.numCapVertices = 2;
        trail.alignment = LineAlignment.View;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;
        allTrails.Add(trail);
    }
}
