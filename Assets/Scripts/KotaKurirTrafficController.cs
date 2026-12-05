using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class KotaKurirTrafficController : MonoBehaviour
{
    [Header("City Street Grid")]
    [SerializeField] private float gridOrigin = -350f;
    [SerializeField, Min(20f)] private float blockSpacing = 100f;
    [SerializeField, Min(2)] private int gridCount = 8;
    [SerializeField] private float laneOffset = 2.2f;
    [SerializeField] private float roadSurfaceY = 0.015f;
    [SerializeField, Min(4f)] private float intersectionRadius = 10.5f;

    [Header("Traffic Timing & Safety")]
    [SerializeField, Min(6f)] private float signalCycleSeconds = 16f;
    [SerializeField, Min(1f)] private float acceleration = 8.5f;
    [SerializeField, Min(2f)] private float brakingDeceleration = 20f;
    [SerializeField, Min(1.5f)] private float minBumperGap = 4.2f;
    [SerializeField] private Transform courierPlayer;
    [SerializeField] private KotaKurirTrafficVehicle[] vehicles;

    private static readonly int[] DirX = { 0, 0, 1, -1 };
    private static readonly int[] DirZ = { 1, -1, 0, 0 };
    private readonly int[] candXBuf = new int[3];
    private readonly int[] candZBuf = new int[3];
    private readonly float[] weightBuf = new float[3];

    private float straightLength;
    private readonly Dictionary<int, List<KotaKurirTrafficVehicle>> laneBuckets = new();
    private readonly Dictionary<int, List<KotaKurirTrafficVehicle>> intersectionBuckets = new();

    private void Awake()
    {
        straightLength = Mathf.Max(10f, blockSpacing - 2f * intersectionRadius);
        if (vehicles == null || vehicles.Length == 0)
            vehicles = GetComponentsInChildren<KotaKurirTrafficVehicle>(false);

        if (courierPlayer == null)
        {
            var playerGo = GameObject.Find("Courier Player");
            if (playerGo != null) courierPlayer = playerGo.transform;
        }

        for (int i = 0; i < vehicles.Length; i++)
        {
            if (vehicles[i] == null) continue;
            vehicles[i].InitializeRuntime(i + 1);
            ApplyStraightPose(vehicles[i], immediate: true);
        }
    }

    private void FixedUpdate()
    {
        if (vehicles == null || vehicles.Length == 0) return;

        float dt = Time.fixedDeltaTime;
        float now = Time.time;
        RebuildSpatialBuckets();

        for (int i = 0; i < vehicles.Length; i++)
        {
            var v = vehicles[i];
            if (v == null || !v.isActiveAndEnabled) continue;
            StepVehicle(v, dt, now);
        }
    }

    private void RebuildSpatialBuckets()
    {
        foreach (var kv in laneBuckets) kv.Value.Clear();
        foreach (var kv in intersectionBuckets) kv.Value.Clear();

        for (int i = 0; i < vehicles.Length; i++)
        {
            var v = vehicles[i];
            if (v == null || !v.isActiveAndEnabled) continue;

            if (v.InIntersection)
            {
                int nodeKey = NodeKey(v.CurToX, v.CurToZ);
                if (!intersectionBuckets.TryGetValue(nodeKey, out var nList))
                {
                    nList = new List<KotaKurirTrafficVehicle>(4);
                    intersectionBuckets[nodeKey] = nList;
                }
                nList.Add(v);
            }
            else
            {
                int segKey = SegmentKey(v.CurFromX, v.CurFromZ, v.CurToX, v.CurToZ);
                if (!laneBuckets.TryGetValue(segKey, out var sList))
                {
                    sList = new List<KotaKurirTrafficVehicle>(4);
                    laneBuckets[segKey] = sList;
                }
                sList.Add(v);
            }
        }
    }

    private void StepVehicle(KotaKurirTrafficVehicle v, float dt, float now)
    {
        float targetSpeed = v.CruiseSpeed;

        // Yield politely if the courier player is right in front of the front bumper on the street
        if (courierPlayer != null)
        {
            Vector3 toPlayer = courierPlayer.position - v.Body.position;
            if (Mathf.Abs(toPlayer.y) < 2.6f)
            {
                Vector3 fwd = v.Body.rotation * Vector3.forward;
                float ahead = Vector3.Dot(toPlayer, fwd);
                float halfLen = v.VehicleLength * 0.5f;
                if (ahead > halfLen && ahead < halfLen + 7.5f)
                {
                    Vector3 latVec = toPlayer - fwd * ahead;
                    latVec.y = 0f;
                    if (latVec.sqrMagnitude < 2.2f * 2.2f)
                        targetSpeed = 0f;
                }
            }
        }

        if (!v.InIntersection)
        {
            // 1. Check car ahead on the same straight lane segment
            int segKey = SegmentKey(v.CurFromX, v.CurFromZ, v.CurToX, v.CurToZ);
            if (laneBuckets.TryGetValue(segKey, out var sameLane))
            {
                float nearestGap = float.MaxValue;
                KotaKurirTrafficVehicle leader = null;
                for (int i = 0; i < sameLane.Count; i++)
                {
                    var other = sameLane[i];
                    if (other == v) continue;
                    float centerDelta = other.DistanceAlongSegment - v.DistanceAlongSegment;
                    if (centerDelta <= 0f) continue;
                    float bumperGap = centerDelta - 0.5f * (v.VehicleLength + other.VehicleLength);
                    if (bumperGap < nearestGap)
                    {
                        nearestGap = bumperGap;
                        leader = other;
                    }
                }

                if (leader != null)
                {
                    if (nearestGap <= minBumperGap)
                        targetSpeed = 0f;
                    else if (nearestGap < minBumperGap + 10f)
                    {
                        float t = (nearestGap - minBumperGap) / 10f;
                        targetSpeed = Mathf.Min(targetSpeed, Mathf.Lerp(leader.CurrentSpeed * 0.8f, v.CruiseSpeed, t));
                    }
                }
            }

            // 2. Approach intersection: check signal & intersection clearance
            float distToStopLine = straightLength - v.DistanceAlongSegment - v.VehicleLength * 0.5f;
            if (distToStopLine < 14f)
            {
                bool mustStop = !CanEnterIntersection(v, now);
                if (mustStop)
                {
                    if (distToStopLine <= 0.6f)
                        targetSpeed = 0f;
                    else
                        targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(2f * brakingDeceleration * 0.6f * distToStopLine));
                }
            }

            UpdateSpeed(v, targetSpeed, dt);
            v.DistanceAlongSegment += v.CurrentSpeed * dt;

            if (v.DistanceAlongSegment >= straightLength)
            {
                if (CanEnterIntersection(v, now) && ChooseAndBeginTurn(v))
                {
                    float carry = v.DistanceAlongSegment - straightLength;
                    v.DistanceAlongSegment = straightLength;
                    v.TurnDistance = Mathf.Min(carry, v.TurnLength * 0.5f);
                    ApplyTurnPose(v);
                    return;
                }

                v.DistanceAlongSegment = straightLength - 0.05f;
                v.CurrentSpeed = 0f;
            }

            ApplyStraightPose(v, immediate: false);
        }
        else
        {
            // Inside intersection: check if any other car inside the same intersection is right ahead of us
            int nodeKey = NodeKey(v.CurToX, v.CurToZ);
            if (intersectionBuckets.TryGetValue(nodeKey, out var inNode))
            {
                Vector3 myPos = v.Body.position;
                Vector3 myFwd = v.Body.rotation * Vector3.forward;
                for (int i = 0; i < inNode.Count; i++)
                {
                    var other = inNode[i];
                    if (other == v) continue;
                    Vector3 delta = other.Body.position - myPos;
                    delta.y = 0f;
                    float ahead = Vector3.Dot(delta, myFwd);
                    if (ahead > 0f && ahead < v.VehicleLength + 3.5f)
                    {
                        Vector3 lat = delta - myFwd * ahead;
                        if (lat.sqrMagnitude < 2.4f * 2.4f)
                            targetSpeed = Mathf.Min(targetSpeed, other.CurrentSpeed * 0.5f);
                    }
                }
            }

            // Also check entry of outgoing lane so we don't rear-end a stopped car right after the crosswalk
            int nextSegKey = SegmentKey(v.CurToX, v.CurToZ, v.NextToX, v.NextToZ);
            if (laneBuckets.TryGetValue(nextSegKey, out var nextLane))
            {
                float remTurn = v.TurnLength - v.TurnDistance;
                for (int i = 0; i < nextLane.Count; i++)
                {
                    var other = nextLane[i];
                    float bumperDist = remTurn + other.DistanceAlongSegment - 0.5f * (v.VehicleLength + other.VehicleLength);
                    if (bumperDist <= minBumperGap)
                        targetSpeed = 0f;
                    else if (bumperDist < minBumperGap + 8f)
                        targetSpeed = Mathf.Min(targetSpeed, other.CurrentSpeed);
                }
            }

            // Slightly gentler speed while turning 90 degrees
            bool isTurning = (v.NextToX - v.CurToX) != (v.CurToX - v.CurFromX) || (v.NextToZ - v.CurToZ) != (v.CurToZ - v.CurFromZ);
            if (isTurning)
                targetSpeed = Mathf.Min(targetSpeed, v.CruiseSpeed * 0.72f);

            UpdateSpeed(v, targetSpeed, dt);
            v.TurnDistance += v.CurrentSpeed * dt;

            if (v.TurnDistance >= v.TurnLength)
            {
                float carry = v.TurnDistance - v.TurnLength;
                v.CurFromX = v.CurToX;
                v.CurFromZ = v.CurToZ;
                v.CurToX = v.NextToX;
                v.CurToZ = v.NextToZ;
                v.InIntersection = false;
                v.DistanceAlongSegment = Mathf.Clamp(carry, 0f, straightLength * 0.5f);
                ApplyStraightPose(v, immediate: false);
                return;
            }

            ApplyTurnPose(v);
        }
    }

    private void UpdateSpeed(KotaKurirTrafficVehicle v, float targetSpeed, float dt)
    {
        float rate = targetSpeed < v.CurrentSpeed ? brakingDeceleration : acceleration;
        v.CurrentSpeed = Mathf.MoveTowards(v.CurrentSpeed, targetSpeed, rate * dt);
    }

    private bool CanEnterIntersection(KotaKurirTrafficVehicle v, float now)
    {
        int ix = v.CurToX;
        int iz = v.CurToZ;

        // Outer corners (2-way L-bends) have no opposing cross-street conflict
        bool isCorner = (ix == 0 || ix == gridCount - 1) && (iz == 0 || iz == gridCount - 1);
        if (!isCorner)
        {
            bool nsApproach = v.CurToZ != v.CurFromZ;
            float phaseOffset = (ix * 1.7f + iz * 2.3f) % signalCycleSeconds;
            float t = Mathf.Repeat(now + phaseOffset, signalCycleSeconds);
            float half = signalCycleSeconds * 0.5f;
            float greenWindow = half - 1.5f; // 1.5s all-red clearance between phases

            bool green = nsApproach ? (t < greenWindow) : (t >= half && t < half + greenWindow);
            if (!green) return false;
        }

        // Check if intersection box already has a conflicting vehicle inside
        int nodeKey = NodeKey(ix, iz);
        if (intersectionBuckets.TryGetValue(nodeKey, out var inside))
        {
            for (int i = 0; i < inside.Count; i++)
            {
                var other = inside[i];
                if (other == v) continue;
                // Allow simultaneous opposite parallel flow, block close/crossing conflicts
                bool sameOrOppositeAxis = ((other.CurToZ != other.CurFromZ) == (v.CurToZ != v.CurFromZ));
                if (!sameOrOppositeAxis) return false;
                if (other.CurFromX == v.CurFromX && other.CurFromZ == v.CurFromZ && other.TurnDistance < v.VehicleLength + 3.5f)
                    return false;
                // Wait if oncoming car is making a wide right turn across our lane
                bool otherTurningRight = IsRightTurn(other.CurFromX, other.CurFromZ, other.CurToX, other.CurToZ, other.NextToX, other.NextToZ);
                if (otherTurningRight && other.TurnDistance < other.TurnLength * 0.8f)
                    return false;
            }
        }

        return HasAnyOpenExit(v.CurFromX, v.CurFromZ, ix, iz, v.VehicleLength);
    }

    private bool HasAnyOpenExit(int fx, int fz, int ix, int iz, float myLength)
    {
        for (int k = 0; k < 4; k++)
        {
            int nx = ix + DirX[k];
            int nz = iz + DirZ[k];
            if (nx < 0 || nx >= gridCount || nz < 0 || nz >= gridCount) continue;
            if (nx == fx && nz == fz) continue;
            if (IsExitClear(ix, iz, nx, nz, myLength)) return true;
        }
        return false;
    }

    private bool IsExitClear(int ix, int iz, int nx, int nz, float myLength)
    {
        int key = SegmentKey(ix, iz, nx, nz);
        if (!laneBuckets.TryGetValue(key, out var list)) return true;
        float needed = myLength + minBumperGap + 1.5f;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].DistanceAlongSegment < needed)
                return false;
        }
        return true;
    }

    private bool ChooseAndBeginTurn(KotaKurirTrafficVehicle v)
    {
        int fx = v.CurFromX, fz = v.CurFromZ;
        int ix = v.CurToX, iz = v.CurToZ;
        int inDx = ix - fx, inDz = iz - fz;

        int count = 0;
        float weightSum = 0f;

        for (int k = 0; k < 4; k++)
        {
            int nx = ix + DirX[k];
            int nz = iz + DirZ[k];
            if (nx < 0 || nx >= gridCount || nz < 0 || nz >= gridCount) continue;
            if (nx == fx && nz == fz) continue;
            if (!IsExitClear(ix, iz, nx, nz, v.VehicleLength)) continue;

            bool straight = (DirX[k] == inDx && DirZ[k] == inDz);
            float w = straight ? 0.56f : 0.22f;
            candXBuf[count] = nx;
            candZBuf[count] = nz;
            weightBuf[count] = w;
            weightSum += w;
            count++;
        }

        if (count == 0) return false;

        int pick = count - 1;
        float r = v.NextRandom01() * weightSum;
        float accum = 0f;
        for (int i = 0; i < count; i++)
        {
            accum += weightBuf[i];
            if (r <= accum)
            {
                pick = i;
                break;
            }
        }

        int outX = candXBuf[pick];
        int outZ = candZBuf[pick];

        Vector3 inDir = new Vector3(inDx, 0f, inDz);
        Vector3 outDir = new Vector3(outX - ix, 0f, outZ - iz);
        Vector3 inLeft = new Vector3(-inDir.z, 0f, inDir.x);
        Vector3 outLeft = new Vector3(-outDir.z, 0f, outDir.x);
        Vector3 nodeCenter = GridToWorld(ix, iz);

        Vector3 p0 = nodeCenter - inDir * intersectionRadius + inLeft * laneOffset;
        Vector3 p2 = nodeCenter + outDir * intersectionRadius + outLeft * laneOffset;
        Vector3 p1 = (inDx == (outX - ix) && inDz == (outZ - iz))
            ? 0.5f * (p0 + p2)
            : nodeCenter + (inLeft + outLeft) * laneOffset;

        v.NextToX = outX;
        v.NextToZ = outZ;
        v.TurnP0 = p0;
        v.TurnP1 = p1;
        v.TurnP2 = p2;
        v.TurnLength = ApproximateBezierLength(p0, p1, p2);
        v.TurnDistance = 0f;
        v.InIntersection = true;

        int nodeKey = NodeKey(ix, iz);
        if (!intersectionBuckets.TryGetValue(nodeKey, out var nList))
        {
            nList = new List<KotaKurirTrafficVehicle>(4);
            intersectionBuckets[nodeKey] = nList;
        }
        nList.Add(v);
        return true;
    }

    private static bool IsRightTurn(int fx, int fz, int ix, int iz, int nx, int nz)
    {
        int inDx = ix - fx, inDz = iz - fz;
        int outDx = nx - ix, outDz = nz - iz;
        // Right normal of (inDx, inDz) is (inDz, -inDx)
        return outDx == inDz && outDz == -inDx;
    }

    private void ApplyStraightPose(KotaKurirTrafficVehicle v, bool immediate)
    {
        Vector3 dir = new Vector3(v.CurToX - v.CurFromX, 0f, v.CurToZ - v.CurFromZ);
        Vector3 left = new Vector3(-dir.z, 0f, dir.x);
        Vector3 laneStart = GridToWorld(v.CurFromX, v.CurFromZ) + dir * intersectionRadius + left * laneOffset;
        Vector3 pos = laneStart + dir * v.DistanceAlongSegment;
        pos.y = roadSurfaceY;
        Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

        if (immediate)
        {
            v.transform.SetPositionAndRotation(pos, rot);
            v.Body.position = pos;
            v.Body.rotation = rot;
        }
        else
        {
            v.Body.MovePosition(pos);
            v.Body.MoveRotation(rot);
        }
    }

    private void ApplyTurnPose(KotaKurirTrafficVehicle v)
    {
        float t = v.TurnLength > 0.001f ? Mathf.Clamp01(v.TurnDistance / v.TurnLength) : 1f;
        float u = 1f - t;
        Vector3 pos = u * u * v.TurnP0 + 2f * u * t * v.TurnP1 + t * t * v.TurnP2;
        pos.y = roadSurfaceY;

        Vector3 tangent = 2f * u * (v.TurnP1 - v.TurnP0) + 2f * t * (v.TurnP2 - v.TurnP1);
        tangent.y = 0f;
        Quaternion rot = tangent.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(tangent.normalized, Vector3.up)
            : v.Body.rotation;

        v.Body.MovePosition(pos);
        v.Body.MoveRotation(rot);
    }

    private Vector3 GridToWorld(int gx, int gz)
    {
        return new Vector3(gridOrigin + gx * blockSpacing, roadSurfaceY, gridOrigin + gz * blockSpacing);
    }

    private static float ApproximateBezierLength(Vector3 p0, Vector3 p1, Vector3 p2)
    {
        const int steps = 8;
        float len = 0f;
        Vector3 prev = p0;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            float u = 1f - t;
            Vector3 pt = u * u * p0 + 2f * u * t * p1 + t * t * p2;
            len += Vector3.Distance(prev, pt);
            prev = pt;
        }
        return Mathf.Max(0.1f, len);
    }

    private static int NodeKey(int x, int z) => (x << 8) | z;
    private static int SegmentKey(int fx, int fz, int tx, int tz) => (fx << 24) | (fz << 16) | (tx << 8) | tz;

    public void SetVehicles(KotaKurirTrafficVehicle[] list)
    {
        vehicles = list;
    }
}
