using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class KotaKurirTrafficVehicle : MonoBehaviour
{
    [Header("Initial Grid Segment")]
    [SerializeField] private int fromX;
    [SerializeField] private int fromZ;
    [SerializeField] private int toX;
    [SerializeField] private int toZ = 1;
    [SerializeField, Min(0f)] private float initialDistance;

    [Header("Motion")]
    [SerializeField, Min(2f)] private float cruiseSpeed = 12f;
    [SerializeField, Min(2f)] private float vehicleLength = 4.8f;

    public Rigidbody Body { get; private set; }
    public float CruiseSpeed => cruiseSpeed;
    public float VehicleLength => vehicleLength;

    // Runtime state managed by KotaKurirTrafficController
    internal int CurFromX { get; set; }
    internal int CurFromZ { get; set; }
    internal int CurToX { get; set; }
    internal int CurToZ { get; set; }
    internal int NextToX { get; set; }
    internal int NextToZ { get; set; }
    internal bool InIntersection { get; set; }
    internal float DistanceAlongSegment { get; set; }
    internal float TurnDistance { get; set; }
    internal float TurnLength { get; set; }
    internal Vector3 TurnP0 { get; set; }
    internal Vector3 TurnP1 { get; set; }
    internal Vector3 TurnP2 { get; set; }
    internal float CurrentSpeed { get; set; }
    internal uint RngState { get; set; }

    public void ConfigureInitialRoute(int fx, int fz, int tx, int tz, float distance, float speed, float length)
    {
        fromX = fx;
        fromZ = fz;
        toX = tx;
        toZ = tz;
        initialDistance = distance;
        cruiseSpeed = speed;
        vehicleLength = length;
    }

    internal void InitializeRuntime(int index)
    {
        Body = GetComponent<Rigidbody>();
        Body.isKinematic = true;
        Body.useGravity = false;
        Body.interpolation = RigidbodyInterpolation.Interpolate;

        CurFromX = fromX;
        CurFromZ = fromZ;
        CurToX = toX;
        CurToZ = toZ;
        InIntersection = false;
        DistanceAlongSegment = initialDistance;
        CurrentSpeed = cruiseSpeed * 0.85f;
        RngState = (uint)(index * 747796405u + 2891336453u);
        if (RngState == 0u) RngState = 1u;
    }

    internal float NextRandom01()
    {
        uint x = RngState;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        RngState = x;
        return (x & 0x00FFFFFFu) / 16777216f;
    }
}
