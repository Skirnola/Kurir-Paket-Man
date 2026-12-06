using UnityEngine;
public sealed class CourierMissionSite : MonoBehaviour
{
    public enum SiteKind { GroundPickup, RooftopPickup, BuildingEntrance }
    public SiteKind kind;
    public string locationName;
    public bool reachable = true;
}
