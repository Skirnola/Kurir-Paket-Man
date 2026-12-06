using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class CourierRopePhysics : MonoBehaviour
{
    private enum RopeState
    {
        Hidden,
        Attached,
        Retracting
    }

    [Header("3D Rope Asset")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private GameObject ropeModelAsset;
    [SerializeField] private Material ropeOverrideMaterial;
    [SerializeField, Range(8, 28)] private int segmentCount = 16;
    [SerializeField, Range(0.15f, 1f)] private float meshSliceFraction = 0.28f;
    [SerializeField, Min(0.3f)] private float thicknessScale = 1.55f;
    [SerializeField, Range(1.0f, 1.12f)] private float jointOverlap = 1.035f;

    [Header("Verlet Physics")]
    [SerializeField, Min(0.1f)] private float gravityScale = 1.85f;
    [SerializeField, Range(0.90f, 0.999f)] private float airDamping = 0.986f;
    [SerializeField, Range(3, 24)] private int solverIterations = 6;
    [SerializeField, Min(0.02f)] private float collisionRadius = 0.12f;

    [Header("Launch & Release Feel")]
    [SerializeField, Min(0.01f)] private float shootDuration = 0.085f;
    [SerializeField, Min(0.02f)] private float retractDuration = 0.15f;
    [SerializeField, Min(0f)] private float launchWhipAmplitude = 0.75f;

    private const int IgnoreRaycastLayer = 2;

    private Transform linkContainer;
    private Transform[] linkTransforms;
    private Renderer[] linkRenderers;
    private Mesh alignedUnitRopeMesh;

    private Vector3[] pos;
    private Vector3[] prevPos;
    private Vector3[] prevStepPos;
    private Vector3[] renderNodes;

    private RopeState state = RopeState.Hidden;
    private Transform attachedAnchor;
    private Vector3 lastAnchorWorldPos;
    private float currentRopeLimit;
    private float stateTimer;
    private Vector3 whipAxis;
    private int collisionMask;
    private readonly Collider[] overlapBuffer = new Collider[8];

    public bool IsVisible => state != RopeState.Hidden;
    public int SegmentCount => segmentCount;

    private void Awake()
    {
        // Collide against solid world layers, excluding Ignore Raycast (Courier Player + Rope links)
        collisionMask = Physics.DefaultRaycastLayers & ~(1 << IgnoreRaycastLayer);
        BuildAlignedMeshAndPool();
        SetLinksVisible(false);
    }

    private void OnDestroy()
    {
        if (linkContainer != null)
            Destroy(linkContainer.gameObject);
        if (alignedUnitRopeMesh != null)
            Destroy(alignedUnitRopeMesh);
    }

    public void Attach(Vector3 startWorldPos, Transform anchor, float initialRopeLimit, Vector3 courierVelocity)
    {
        if (anchor == null || linkTransforms == null) return;

        attachedAnchor = anchor;
        lastAnchorWorldPos = anchor.position;
        currentRopeLimit = Mathf.Max(1.6f, initialRopeLimit);
        stateTimer = 0f;
        state = RopeState.Attached;

        Vector3 toAnchor = (lastAnchorWorldPos - startWorldPos);
        Vector3 dir = toAnchor.sqrMagnitude > 0.001f ? toAnchor.normalized : Vector3.forward;
        whipAxis = Vector3.Cross(dir, Vector3.up);
        if (whipAxis.sqrMagnitude < 0.001f)
            whipAxis = Vector3.Cross(dir, Vector3.right);
        whipAxis.Normalize();

        Vector3 stepVel = courierVelocity * (Time.fixedDeltaTime * 0.45f);
        int nodeCount = segmentCount + 1;
        for (int i = 0; i < nodeCount; i++)
        {
            // Start bunched near courier hand so shoot-out wave travels cleanly to anchor
            float u = i / (float)segmentCount;
            Vector3 p = Vector3.Lerp(startWorldPos, Vector3.Lerp(startWorldPos, lastAnchorWorldPos, 0.22f), u);
            pos[i] = p;
            prevPos[i] = p - stepVel * (1f - u);
            prevStepPos[i] = p;
            renderNodes[i] = p;
        }

        SetLinksVisible(true);
        UpdateLinkTransforms(startWorldPos, pos[segmentCount]);
    }

    public void SetTargetRopeLimit(float ropeLimit)
    {
        currentRopeLimit = Mathf.Max(1.6f, ropeLimit);
    }

    public void Release()
    {
        if (state == RopeState.Hidden) return;
        if (attachedAnchor != null)
            lastAnchorWorldPos = attachedAnchor.position;
        attachedAnchor = null;
        stateTimer = 0f;
        state = RopeState.Retracting;
    }

    public void ResetImmediate()
    {
        attachedAnchor = null;
        state = RopeState.Hidden;
        stateTimer = 0f;
        SetLinksVisible(false);
    }

    private void FixedUpdate()
    {
        if (state == RopeState.Hidden || pos == null) return;

        float dt = Time.fixedDeltaTime;
        stateTimer += dt;

        int nodeCount = segmentCount + 1;
        for (int i = 0; i < nodeCount; i++)
            prevStepPos[i] = pos[i];

        Vector3 startPin = GetHandWorldPos();
        Vector3 endPin;

        if (state == RopeState.Attached)
        {
            if (attachedAnchor == null)
            {
                Release();
                return;
            }
            lastAnchorWorldPos = attachedAnchor.position;
            float shootT = shootDuration > 0.001f ? Mathf.Clamp01(stateTimer / shootDuration) : 1f;
            float easedShoot = 1f - (1f - shootT) * (1f - shootT);
            endPin = Vector3.Lerp(startPin, lastAnchorWorldPos, easedShoot);
        }
        else // Retracting
        {
            float retractT = retractDuration > 0.001f ? Mathf.Clamp01(stateTimer / retractDuration) : 1f;
            if (retractT >= 1f)
            {
                ResetImmediate();
                return;
            }
            endPin = Vector3.Lerp(lastAnchorWorldPos, startPin, retractT * retractT);
        }

        // 1. Verlet integration on interior nodes
        Vector3 accel = Physics.gravity * gravityScale;
        float maxStepDisp = 45f * dt;
        float maxStepSq = maxStepDisp * maxStepDisp;

        for (int i = 1; i < segmentCount; i++)
        {
            Vector3 vel = (pos[i] - prevPos[i]) * airDamping;
            if (vel.sqrMagnitude > maxStepSq)
                vel = vel.normalized * maxStepDisp;

            prevPos[i] = pos[i];
            pos[i] += vel + accel * (dt * dt);
        }

        // Apply ballistic whip wave during initial shoot-out & latch
        float whipWindow = shootDuration * 2.4f;
        float whipDecay = state == RopeState.Attached && whipWindow > 0.001f
            ? 1f - Mathf.Clamp01(stateTimer / whipWindow)
            : 0f;
        if (whipDecay > 0f && launchWhipAmplitude > 0f)
        {
            for (int i = 1; i < segmentCount; i++)
            {
                float u = i / (float)segmentCount;
                float envelope = Mathf.Sin(u * Mathf.PI);
                float wave = Mathf.Sin(u * Mathf.PI * 2.5f - stateTimer * 42f);
                pos[i] += whipAxis * (launchWhipAmplitude * whipDecay * envelope * wave * dt * 22f);
            }
        }

        pos[0] = startPin;
        pos[segmentCount] = endPin;

        // 2. Jakobsen distance constraints + natural compliance + world obstacle push-out
        float chordDist = Vector3.Distance(startPin, endPin);
        float slack = Mathf.Max(0f, currentRopeLimit - chordDist);
        float tautCompliance = chordDist * (0.012f + 0.035f * whipDecay);
        float desiredTotalLength = state == RopeState.Attached
            ? chordDist + tautCompliance + Mathf.Min(slack, chordDist * 0.22f)
            : chordDist * 1.05f + 0.35f;
        float segRestLen = Mathf.Max(0.05f, desiredTotalLength / segmentCount);

        for (int iter = 0; iter < solverIterations; iter++)
        {
            pos[0] = startPin;
            pos[segmentCount] = endPin;

            // Alternate forward/backward sweep so tension propagates symmetrically from both ends
            if ((iter & 1) == 0)
            {
                for (int i = 0; i < segmentCount; i++)
                    SolveLink(i, segRestLen);
            }
            else
            {
                for (int i = segmentCount - 1; i >= 0; i--)
                    SolveLink(i, segRestLen);
            }

            if (iter == solverIterations - 1)
                ResolveWorldCollisions();
        }

        pos[0] = startPin;
        pos[segmentCount] = endPin;
    }

    private void SolveLink(int i, float segRestLen)
    {
        Vector3 a = pos[i];
        Vector3 b = pos[i + 1];
        Vector3 delta = b - a;
        float d = delta.magnitude;
        if (d < 0.00001f) return;

        // Rope is unilateral: resist stretching strongly, allow slight compression when slack waves pass
        float stiffness = d > segRestLen ? 1f : 0.35f;
        float diff = ((d - segRestLen) / d) * stiffness;
        if (i == 0)
            pos[i + 1] -= delta * diff;
        else if (i + 1 == segmentCount)
            pos[i] += delta * diff;
        else
        {
            Vector3 corr = delta * (diff * 0.5f);
            pos[i] += corr;
            pos[i + 1] -= corr;
        }
    }

    private void ResolveWorldCollisions()
    {
        for (int i = 2; i < segmentCount - 1; i++)
        {
            Vector3 p = pos[i];
            int count = Physics.OverlapSphereNonAlloc(p, collisionRadius, overlapBuffer, collisionMask, QueryTriggerInteraction.Ignore);
            for (int c = 0; c < count; c++)
            {
                var col = overlapBuffer[c];
                if (col == null) continue;
                // ClosestPoint works on BoxCollider, SphereCollider, CapsuleCollider, and convex MeshCollider
                if (col is MeshCollider mc && !mc.convex) continue;

                Vector3 closest = col.ClosestPoint(p);
                Vector3 push = p - closest;
                float dist = push.magnitude;
                if (dist > 0.0001f && dist < collisionRadius)
                    p = closest + (push / dist) * collisionRadius;
            }
            pos[i] = p;
        }
    }

    private void LateUpdate()
    {
        if (state == RopeState.Hidden || linkTransforms == null) return;

        Vector3 liveHand = GetHandWorldPos();
        Vector3 liveTip;
        if (state == RopeState.Attached && attachedAnchor != null)
        {
            lastAnchorWorldPos = attachedAnchor.position;
            float shootT = shootDuration > 0.001f ? Mathf.Clamp01(stateTimer / shootDuration) : 1f;
            float easedShoot = 1f - (1f - shootT) * (1f - shootT);
            liveTip = Vector3.Lerp(liveHand, lastAnchorWorldPos, easedShoot);
        }
        else
        {
            float alphaR = Mathf.Clamp01((Time.time - Time.fixedTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime));
            liveTip = Vector3.Lerp(prevStepPos[segmentCount], pos[segmentCount], alphaR);
        }

        float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime));
        Vector3 simStart = Vector3.Lerp(prevStepPos[0], pos[0], alpha);
        Vector3 simEnd = Vector3.Lerp(prevStepPos[segmentCount], pos[segmentCount], alpha);
        Vector3 startShift = liveHand - simStart;
        Vector3 endShift = liveTip - simEnd;

        renderNodes[0] = liveHand;
        renderNodes[segmentCount] = liveTip;
        for (int i = 1; i < segmentCount; i++)
        {
            float u = i / (float)segmentCount;
            Vector3 interp = Vector3.Lerp(prevStepPos[i], pos[i], alpha);
            renderNodes[i] = interp + Vector3.Lerp(startShift, endShift, u);
        }

        UpdateLinkTransforms(liveHand, liveTip);
    }

    private void UpdateLinkTransforms(Vector3 liveHand, Vector3 liveTip)
    {
        // Parallel-transport frame along the rope so helical braid twist never flips overhead
        Vector3 firstDelta = renderNodes[1] - liveHand;
        Vector3 prevTangent = firstDelta.sqrMagnitude > 0.000001f ? firstDelta.normalized : Vector3.forward;
        Vector3 refUp = Mathf.Abs(Vector3.Dot(prevTangent, Vector3.up)) < 0.92f ? Vector3.up : Vector3.right;
        Vector3 normal = Vector3.ProjectOnPlane(refUp, prevTangent).normalized;
        if (normal.sqrMagnitude < 0.001f) normal = Vector3.right;

        for (int i = 0; i < segmentCount; i++)
        {
            Vector3 a = renderNodes[i];
            Vector3 b = i + 1 == segmentCount ? liveTip : renderNodes[i + 1];
            Vector3 delta = b - a;
            float segLen = delta.magnitude;

            if (segLen < 0.0005f)
            {
                linkRenderers[i].enabled = false;
                continue;
            }

            linkRenderers[i].enabled = true;
            Vector3 tangent = delta / segLen;
            normal = (Quaternion.FromToRotation(prevTangent, tangent) * normal);
            normal = Vector3.ProjectOnPlane(normal, tangent);
            if (normal.sqrMagnitude < 0.0001f)
                normal = Vector3.ProjectOnPlane(Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right, tangent);
            normal.Normalize();
            prevTangent = tangent;

            float zScale = i + 1 == segmentCount ? segLen : segLen * jointOverlap;
            var lt = linkTransforms[i];
            lt.SetPositionAndRotation(a, Quaternion.LookRotation(tangent, normal));
            lt.localScale = new Vector3(thicknessScale, thicknessScale, zScale);
        }
    }

    private Vector3 GetHandWorldPos()
    {
        return handSocket != null ? handSocket.position : transform.position + Vector3.up * 0.42f;
    }

    private void SetLinksVisible(bool visible)
    {
        if (linkContainer != null && linkContainer.gameObject.activeSelf != visible)
            linkContainer.gameObject.SetActive(visible);
    }

    private void BuildAlignedMeshAndPool()
    {
        int nodeCount = segmentCount + 1;
        pos = new Vector3[nodeCount];
        prevPos = new Vector3[nodeCount];
        prevStepPos = new Vector3[nodeCount];
        renderNodes = new Vector3[nodeCount];

        Mesh sourceMesh = null;
        Material sourceMat = ropeOverrideMaterial;
        if (ropeModelAsset != null)
        {
            var mf = ropeModelAsset.GetComponentInChildren<MeshFilter>(true);
            if (mf != null) sourceMesh = mf.sharedMesh;
            if (sourceMat == null)
            {
                var mr = ropeModelAsset.GetComponentInChildren<Renderer>(true);
                if (mr != null) sourceMat = mr.sharedMaterial;
            }
        }

        alignedUnitRopeMesh = sourceMesh != null ? CreateAlignedUnitRopeMesh(sourceMesh, meshSliceFraction) : null;

        var containerGo = new GameObject("Courier 3D Physics Rope");
        containerGo.layer = IgnoreRaycastLayer;
        linkContainer = containerGo.transform;

        linkTransforms = new Transform[segmentCount];
        linkRenderers = new Renderer[segmentCount];

        for (int i = 0; i < segmentCount; i++)
        {
            var linkGo = new GameObject($"Rope Link {i + 1:D2}");
            linkGo.layer = IgnoreRaycastLayer;
            linkGo.transform.SetParent(linkContainer, false);

            var mf = linkGo.AddComponent<MeshFilter>();
            mf.sharedMesh = alignedUnitRopeMesh;

            var mr = linkGo.AddComponent<MeshRenderer>();
            if (sourceMat != null) mr.sharedMaterial = sourceMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            linkTransforms[i] = linkGo.transform;
            linkRenderers[i] = mr;
        }
    }

    private static Mesh CreateAlignedUnitRopeMesh(Mesh src, float sliceFraction)
    {
        Vector3[] verts = src.vertices;
        Vector3[] normals = src.normals;
        Vector2[] uvs = src.uv;
        int[] tris = src.triangles;

        // 1. Find principal rope axis via power iteration on covariance
        Vector3 mean = Vector3.zero;
        for (int i = 0; i < verts.Length; i++) mean += verts[i];
        mean /= Mathf.Max(1, verts.Length);

        Vector3 axis = (src.bounds.max - src.bounds.min).normalized;
        if (axis.sqrMagnitude < 0.001f) axis = Vector3.forward;

        for (int iter = 0; iter < 24; iter++)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 d = verts[i] - mean;
                sum += d * Vector3.Dot(d, axis);
            }
            if (sum.sqrMagnitude > 0.000001f) axis = sum.normalized;
        }

        float minProj = float.MaxValue, maxProj = float.MinValue;
        for (int i = 0; i < verts.Length; i++)
        {
            float p = Vector3.Dot(verts[i] - mean, axis);
            if (p < minProj) minProj = p;
            if (p > maxProj) maxProj = p;
        }

        Vector3 pStart = mean + axis * minProj;
        Vector3 pEnd = mean + axis * maxProj;
        if (pEnd.sqrMagnitude < pStart.sqrMagnitude)
        {
            (pStart, pEnd) = (pEnd, pStart);
            axis = -axis;
        }

        float fullLen = Mathf.Max(0.001f, Vector3.Distance(pStart, pEnd));
        float keepLen = fullLen * Mathf.Clamp(sliceFraction, 0.1f, 1f);
        Quaternion toZ = Quaternion.FromToRotation(axis, Vector3.forward);

        // 2. Slice to keepLen and align onto +Z in [0, 1] with zero off-axis shear
        var remap = new int[verts.Length];
        for (int i = 0; i < remap.Length; i++) remap[i] = -1;

        var outVerts = new List<Vector3>(verts.Length / 3);
        var outNorms = new List<Vector3>(verts.Length / 3);
        var outUvs = uvs != null && uvs.Length == verts.Length ? new List<Vector2>(verts.Length / 3) : null;
        var outTris = new List<int>(tris.Length / 3);

        for (int t = 0; t < tris.Length; t += 3)
        {
            int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
            float d0 = Vector3.Dot(verts[i0] - pStart, axis);
            float d1 = Vector3.Dot(verts[i1] - pStart, axis);
            float d2 = Vector3.Dot(verts[i2] - pStart, axis);
            if (d0 > keepLen && d1 > keepLen && d2 > keepLen) continue;

            int idx0 = MapVertex(i0);
            int idx1 = MapVertex(i1);
            int idx2 = MapVertex(i2);
            outTris.Add(idx0);
            outTris.Add(idx1);
            outTris.Add(idx2);
        }

        int MapVertex(int origIdx)
        {
            int mapped = remap[origIdx];
            if (mapped >= 0) return mapped;

            Vector3 aligned = toZ * (verts[origIdx] - pStart);
            aligned.z = Mathf.Clamp01(aligned.z / keepLen);

            mapped = outVerts.Count;
            remap[origIdx] = mapped;
            outVerts.Add(aligned);
            outNorms.Add(normals != null && origIdx < normals.Length ? (toZ * normals[origIdx]).normalized : Vector3.up);
            if (outUvs != null) outUvs.Add(uvs[origIdx]);
            return mapped;
        }

        var mesh = new Mesh { name = src.name + "_AlignedRopeUnit" };
        if (outVerts.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(outVerts);
        mesh.SetNormals(outNorms);
        if (outUvs != null) mesh.SetUVs(0, outUvs);
        mesh.SetTriangles(outTris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
