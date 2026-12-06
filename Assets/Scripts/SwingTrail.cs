using UnityEngine;

public sealed class SwingTrail : MonoBehaviour
{
    [SerializeField] private CourierRopePhysics ropePhysics;
    [SerializeField] private Rigidbody body;
    [SerializeField] private TrailRenderer[] trails;

    [SerializeField] private float swingMinSpeed = 3f;  // batas kecepatan saat berayun
    [SerializeField] private float airMinSpeed = 2f;    // batas kecepatan saat melayang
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

        if (swinging) airTrail = true;
        else if (IsGrounded()) airTrail = false;

        float minSpeed = swinging ? swingMinSpeed : airMinSpeed;
        bool fast = body.linearVelocity.magnitude >= minSpeed;

        SetEmitting(airTrail && fast);
    }

    private bool IsGrounded()
    {
        return body.linearVelocity.y <= 1f
            && Physics.SphereCast(body.position, 0.34f, Vector3.down, out var hit, 0.59f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.normal.y > 0.65f;
    }

    private void SetEmitting(bool value)
    {
        foreach (var trail in trails)
            if (trail != null) trail.emitting = value;
    }
}