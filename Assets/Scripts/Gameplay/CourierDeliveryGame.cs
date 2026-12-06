using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class CourierDeliveryGame : MonoBehaviour
{
    [SerializeField] private CourierController courier;
    [SerializeField] private CourierCharacterAnimation character;
    [SerializeField] private CourierGameFlow ui;
    [SerializeField] private GameObject[] parcelPrefabs;
    [SerializeField] private GameObject carryParcelPrefab;
    [SerializeField] private CourierMissionSite[] pickupSites;
    [SerializeField] private CourierMissionSite[] dropSites;
    [SerializeField] private Material beamMaterial;
    [SerializeField] private Material ringMaterial;
    private readonly Queue<int> parcelBag = new Queue<int>();
    private GameObject worldParcel;
    private GameObject carriedParcel;
    private GameObject beacon;
    private CourierMissionSite pickup;
    private CourierMissionSite drop;
    private bool started, carrying, busy;
    private float beganAt, referenceSeconds;
    private int deliveries;
    public int Points { get; private set; }
    public bool IsCarrying => carrying;
    public bool Busy => busy;
    public bool Started => started;
    public Vector3 ObjectivePosition => carrying ? drop.transform.position : pickup != null ? pickup.transform.position : courier.transform.position;
    public string ObjectiveName => carrying ? drop.locationName : pickup != null ? pickup.locationName : "";
    public bool ObjectiveOnRoof => !carrying && pickup != null && pickup.kind == CourierMissionSite.SiteKind.RooftopPickup;
    public float ObjectiveDistance => Vector3.Distance(courier.transform.position, ObjectivePosition);
    public int PickupSiteCount => pickupSites.Length;
    public int DropSiteCount => dropSites.Length;
    public int ParcelVariantCount => parcelPrefabs.Length;

    public void StartDeliveries()
    {
        StopDeliveries();
        Points = 0;
        deliveries = 0;
        started = true;
        BeginMission();
    }
    public void StopDeliveries()
    {
        StopAllCoroutines();
        started = carrying = busy = false;
        if (worldParcel != null) Destroy(worldParcel);
        if (carriedParcel != null) Destroy(carriedParcel);
        if (beacon != null) Destroy(beacon);
    }
    private static Bounds ModelBounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
    private static void RemovePhysics(GameObject g)
    {
        foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var r in g.GetComponentsInChildren<Rigidbody>()) Destroy(r);
    }
    private int NextParcel()
    {
        if (parcelBag.Count == 0)
            foreach (int i in Enumerable.Range(0, parcelPrefabs.Length).OrderBy(_ => Random.value)) parcelBag.Enqueue(i);
        return parcelBag.Dequeue();
    }
    private void BeginMission()
    {
        if (!started) return;
        carrying = busy = false;
        var candidates = pickupSites.Where(p => p != null && p.reachable && p != pickup).ToArray();
        bool roof = deliveries > 0 && Random.value < .4f;
        var group = candidates.Where(p => (p.kind == CourierMissionSite.SiteKind.RooftopPickup) == roof).ToArray();
        if (group.Length == 0) group = candidates;
        if (deliveries == 0) group = group.OrderBy(p => Vector3.Distance(courier.transform.position, p.transform.position)).Take(10).ToArray();
        pickup = group[Random.Range(0, group.Length)];
        var destinations = dropSites.Where(p => p != null && Vector3.Distance(p.transform.position, pickup.transform.position) > 50f && Vector3.Distance(p.transform.position, pickup.transform.position) < 330f).ToArray();
        if (destinations.Length == 0) destinations = dropSites;
        drop = destinations[Random.Range(0, destinations.Length)];
        float length = Vector3.Distance(courier.transform.position, pickup.transform.position) + Vector3.Distance(pickup.transform.position, drop.transform.position);
        referenceSeconds = Mathf.Max(35f, length / 4.5f + 15f);

        worldParcel = Instantiate(parcelPrefabs[NextParcel()]);
        worldParcel.name = "Mission Parcel - Random PolyOne Variant";
        RemovePhysics(worldParcel);
        var b = ModelBounds(worldParcel);
        worldParcel.transform.localScale *= .6f / Mathf.Max(b.size.x, b.size.y, b.size.z);
        b = ModelBounds(worldParcel);
        worldParcel.transform.position += pickup.transform.position - new Vector3(b.center.x, b.min.y, b.center.z);
        MakeBeacon(pickup.transform.position);
    }
    private void MakeBeacon(Vector3 position)
    {
        if (beacon != null) Destroy(beacon);
        beacon = new GameObject(carrying ? "Delivery Entrance Beacon" : "Parcel Pickup Beacon");
        beacon.transform.position = position;
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pillar.name = "Glowing Objective Beam";
        Destroy(pillar.GetComponent<Collider>());
        pillar.transform.SetParent(beacon.transform, false);
        pillar.transform.localPosition = Vector3.up * 15f;
        pillar.transform.localScale = new Vector3(.42f, 15f, .42f);
        pillar.GetComponent<Renderer>().sharedMaterial = beamMaterial;
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Objective Ground Indicator";
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(beacon.transform, false);
        ring.transform.localPosition = Vector3.up * .035f;
        ring.transform.localScale = new Vector3(carrying ? 2.2f : 1.4f, .025f, carrying ? 2.2f : 1.4f);
        ring.GetComponent<Renderer>().sharedMaterial = ringMaterial;
        var light = beacon.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, .7f, .15f);
        light.range = 5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;
    }
    private void Update()
    {
        if (!started || busy || ui == null || !ui.IsPlaying) return;
        TryInteract();
    }
    public bool TryInteract()
    {
        if (!started || busy || ObjectiveDistance > 2.8f || Mathf.Abs(courier.transform.position.y - ObjectivePosition.y) > 2.1f) return false;
        busy = true;
        if (carrying) StartCoroutine(CompleteDelivery());
        else CourierSession.Instance.ShowOffer();
        return true;
    }
    public void AcceptParcel()
    {
        if (!started || !busy || carrying) return;
        beganAt = Time.time;
        referenceSeconds = Mathf.Max(25f, Vector3.Distance(pickup.transform.position, drop.transform.position) / 4.5f + 15f);
        if (worldParcel != null) Destroy(worldParcel);
        carrying = true;
        carriedParcel = Instantiate(carryParcelPrefab, character.CarrySocket);
        carriedParcel.name = "Carried Parcel - Fixed Backpack Size";
        RemovePhysics(carriedParcel);
        carriedParcel.transform.localPosition = Vector3.zero;
        carriedParcel.transform.localRotation = Quaternion.identity;
        var b = ModelBounds(carriedParcel);
        carriedParcel.transform.localScale *= .48f / Mathf.Max(b.size.x, b.size.y, b.size.z);
        b = ModelBounds(carriedParcel);
        carriedParcel.transform.position += character.CarrySocket.position - b.center;
        float front = float.NegativeInfinity;
        foreach (var mesh in carriedParcel.GetComponentsInChildren<MeshFilter>())
            foreach (var vertex in mesh.sharedMesh.vertices)
                front = Mathf.Max(front, character.CarrySocket.InverseTransformPoint(mesh.transform.TransformPoint(vertex)).z);
        if (!float.IsInfinity(front)) carriedParcel.transform.localPosition -= Vector3.forward * front;
        MakeBeacon(drop.transform.position);
        busy = false;
    }
    public void DeclineParcel()
    {
        if (worldParcel != null) Destroy(worldParcel);
        if (beacon != null) Destroy(beacon);
        BeginMission();
    }
    public int CalculateReward(float elapsedSeconds)
    {
        return 100 + Mathf.RoundToInt(400f * Mathf.Clamp01(1f - elapsedSeconds / Mathf.Max(1f, referenceSeconds)));
    }
    private IEnumerator CompleteDelivery()
    {
        float elapsed = Time.time - beganAt;
        int reward = CalculateReward(Time.time - beganAt);
        Points += reward;
        CourierProgress.Record(Points);
        CourierAudio.Instance?.PlayDeliverySuccess();
        deliveries++;
        if (carriedParcel != null) Destroy(carriedParcel);
        if (beacon != null) Destroy(beacon);
        ui.ShowPointAward(reward);
        carrying = false;
        CourierSession.Instance.NotifyDelivery(elapsed, reward);
        yield return null;
        BeginMission();
    }
    private void OnDestroy() { StopDeliveries(); }
}
