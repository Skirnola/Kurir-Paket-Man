using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(ConfigurableJoint))]
public sealed class CourierController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Camera followCamera;
    [SerializeField] private Transform spawn;
    [SerializeField] private Transform[] swingAnchors;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private LineRenderer rope;
    [SerializeField] private CourierRopePhysics ropePhysics;

    [Header("Movement")]
    [SerializeField, Min(1f)] private float runSpeed = 9.5f;
    [SerializeField, Min(1f)] private float groundAcceleration = 48f;
    [SerializeField, Min(1f)] private float jumpSpeed = 6.8f;
    [SerializeField, Min(1f)] private float swingAcceleration = 14f;
    [SerializeField, Min(1f)] private float swingRange = 34f;

    private const int WorldMask = Physics.DefaultRaycastLayers;
    private const float SpawnYaw = 65f;
    private const float SpawnPitch = -14f;
    private const float SpawnHeight = .94f;
    private const float HookAimDot = .88f;
    private static readonly Color ReadyColor = new(.40f, 1f, .89f);

    private Rigidbody body;
    private ConfigurableJoint swingJoint;
    private InputActionAsset playerInput;
    private InputAction move;
    private InputAction look;
    private InputAction jump;
    private InputAction swing;
    private Transform attachedAnchor;
    private Transform targetAnchor;
    private Vector2 movement;
    private bool jumpQueued;
    private bool swingHeld;
    private float yaw;
    private float pitch;
    private float targetRopeLength;
    private GUIStyle controlLabel;
    public bool IsSwinging => attachedAnchor != null;
    public bool HasSwingTarget => targetAnchor != null;
    public float LookSensitivity { get; set; } = 1f;
    public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;
    private float actionLockUntil;
    public void LockForAction(float seconds) { actionLockUntil = Time.time + seconds; }
    public void ResetPosition() { if (body != null) ResetCourier(); }
    private bool GameplayActive => CourierGameFlow.Instance == null || CourierGameFlow.Instance.IsPlaying;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        swingJoint = GetComponent<ConfigurableJoint>();
        if (ropePhysics == null)
            ropePhysics = GetComponent<CourierRopePhysics>();
        swingJoint.autoConfigureConnectedAnchor = false;
        swingJoint.anchor = Vector3.zero;
        swingJoint.angularXMotion = ConfigurableJointMotion.Free;
        swingJoint.angularYMotion = ConfigurableJointMotion.Free;
        swingJoint.angularZMotion = ConfigurableJointMotion.Free;
        ReleaseSwing();

        playerInput = Instantiate(inputActions);
        var map = playerInput.FindActionMap("Player", true);
        move = map.FindAction("Move", true);
        look = map.FindAction("Look", true);
        jump = map.FindAction("Jump", true);
        swing = map.AddAction("Swing", InputActionType.Button, "<Mouse>/rightButton");
        swing.AddBinding("<Gamepad>/rightTrigger");
    }

    private void OnEnable()
    {
        playerInput.Enable();
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Start()
    {
        followCamera.fieldOfView = 62f;
        ResetCourier();
    }

    private void OnDisable()
    {
        playerInput.Disable();
        ReleaseSwing();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDestroy()
    {
        Destroy(playerInput);
    }

    private void Update()
    {
        if (!GameplayActive) { movement = Vector2.zero; jumpQueued = false; return; }
        var keyboard = Keyboard.current;
        if (CourierGameFlow.Instance == null && keyboard?.escapeKey.wasPressedThisFrame == true)
            Cursor.lockState = CursorLockMode.None;
        else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current?.leftButton.wasPressedThisFrame == true)
            Cursor.lockState = CursorLockMode.Locked;

        var locked = Cursor.lockState == CursorLockMode.Locked;
        Cursor.visible = !locked;
        if (transform.position.y < -12f || keyboard?.rKey.wasPressedThisFrame == true)
            ResetCourier();

        if (!locked)
        {
            movement = Vector2.zero;
            jumpQueued = false;
            swingHeld = false;
            targetAnchor = null;
            return;
        }

        movement = Time.time < actionLockUntil ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        var mouseDelta = look.ReadValue<Vector2>();
        var sensitivity = look.activeControl?.device is Gamepad ? 150f * Time.deltaTime : .14f;
        yaw = Mathf.Repeat(yaw + mouseDelta.x * sensitivity * LookSensitivity, 360f);
        pitch = Mathf.Clamp(pitch - mouseDelta.y * sensitivity * LookSensitivity, -62f, 65f);
        jumpQueued |= jump.WasPressedThisFrame();
        swingHeld = swing.IsPressed();
    }

    private void FixedUpdate()
    {
        if (!GameplayActive) return;
        var grounded = body.linearVelocity.y <= 1f && Physics.SphereCast(
            body.position, .34f, Vector3.down, out var ground, .59f,
            WorldMask, QueryTriggerInteraction.Ignore) && ground.normal.y > .65f;

        if (!swingHeld && attachedAnchor != null)
            ReleaseSwing();
        else if (swingHeld && attachedAnchor == null && targetAnchor != null)
            AttachSwing(targetAnchor, grounded);

        var direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(movement.x, 0f, movement.y);
        var velocity = body.linearVelocity;

        if (attachedAnchor != null)
        {
            var limit = swingJoint.linearLimit;
            if (limit.limit > targetRopeLength)
            {
                limit.limit = Mathf.MoveTowards(limit.limit, targetRopeLength, 10f * Time.fixedDeltaTime);
                swingJoint.linearLimit = limit;
            }
            if (ropePhysics != null)
                ropePhysics.SetTargetRopeLimit(limit.limit);

            var radial = (attachedAnchor.position - body.position).normalized;
            var drive = Vector3.ProjectOnPlane(direction, radial);
            if (velocity.sqrMagnitude < 32f * 32f || Vector3.Dot(velocity, drive) < 0f)
                body.AddForce(drive * swingAcceleration, ForceMode.Acceleration);
        }
        else
        {
            var horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (grounded)
            {
                horizontal = Vector3.MoveTowards(horizontal, direction * runSpeed, groundAcceleration * Time.fixedDeltaTime);
                velocity = new Vector3(horizontal.x, jumpQueued ? jumpSpeed : velocity.y, horizontal.z);
                body.linearVelocity = velocity;
            }
            else if (horizontal.sqrMagnitude < 15f * 15f || Vector3.Dot(horizontal, direction) < 0f)
            {
                body.AddForce(direction * 4.2f, ForceMode.Acceleration);
            }
        }

        jumpQueued = false;
    }

    private void LateUpdate()
    {
        if (!GameplayActive) return;
        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        var pivot = transform.position + Vector3.up * 1.36f;
        var offset = rotation * new Vector3(.88f, .82f, -6.5f);
        var back = offset.normalized;
        var distance = offset.magnitude;
        if (Physics.SphereCast(pivot, .22f, back, out var hit, distance, WorldMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(.42f, hit.distance - .10f);

        followCamera.transform.SetPositionAndRotation(pivot + back * distance, rotation);
        if (Cursor.lockState == CursorLockMode.Locked && attachedAnchor == null)
            targetAnchor = FindTarget();

        if (attachedAnchor != null && ropePhysics == null && rope != null)
        {
            rope.SetPosition(0, transform.position + Vector3.up * .42f);
            rope.SetPosition(1, attachedAnchor.position);
        }
    }

    private Transform FindTarget()
    {
        var eye = transform.position + Vector3.up * .42f;
        var cameraTransform = followCamera.transform;
        var bestScore = float.NegativeInfinity;
        Transform best = null;
        foreach (var anchor in swingAnchors)
        {
            if (anchor == null)
                continue;

            var distance = Vector3.Distance(eye, anchor.position);
            if (distance < 2f || distance > swingRange)
                continue;

            var alignment = Vector3.Dot(cameraTransform.forward, (anchor.position - cameraTransform.position).normalized);
            if (alignment < HookAimDot || Physics.Linecast(eye, anchor.position, WorldMask, QueryTriggerInteraction.Ignore))
                continue;

            var score = alignment - .17f * (distance / swingRange);
            if (score > bestScore)
            {
                bestScore = score;
                best = anchor;
            }
        }

        return best;
    }

    private void AttachSwing(Transform anchor, bool fromGround)
    {
        attachedAnchor = anchor;
        var offset = anchor.position - body.position;
        targetRopeLength = Mathf.Max(1.6f, offset.magnitude * .81f);
        swingJoint.connectedAnchor = anchor.position;
        swingJoint.linearLimit = new SoftJointLimit { limit = offset.magnitude, contactDistance = .12f };
        SetJointMotion(ConfigurableJointMotion.Limited);

        if (fromGround)
        {
            var velocity = body.linearVelocity;
            var forward = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            velocity += forward * Mathf.Max(0f, 5.5f - Vector3.Dot(velocity, forward));
            velocity.y = Mathf.Max(velocity.y, 6.2f);
            body.linearVelocity = velocity;
        }

        if (ropePhysics != null)
        {
            if (rope != null) rope.enabled = false;
            ropePhysics.Attach(transform.position + Vector3.up * .42f, anchor, offset.magnitude, body.linearVelocity);
        }
        else if (rope != null)
        {
            rope.SetPosition(0, transform.position + Vector3.up * .42f);
            rope.SetPosition(1, anchor.position);
            rope.enabled = true;
        }
    }

    private void ReleaseSwing()
    {
        attachedAnchor = null;
        SetJointMotion(ConfigurableJointMotion.Free);
        if (ropePhysics != null)
            ropePhysics.Release();
        if (rope != null)
            rope.enabled = false;
    }

    private void SetJointMotion(ConfigurableJointMotion motion)
    {
        swingJoint.xMotion = motion;
        swingJoint.yMotion = motion;
        swingJoint.zMotion = motion;
    }

    private void ResetCourier()
    {
        ReleaseSwing();
        if (ropePhysics != null)
            ropePhysics.ResetImmediate();
        targetAnchor = null;
        body.position = spawn.position + Vector3.up * SpawnHeight;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        yaw = SpawnYaw;
        pitch = SpawnPitch;
        jumpQueued = false;
        swingHeld = false;
    }

    private void OnGUI()
    {
        if (CourierGameFlow.Instance != null) return;
        if (Event.current.type != EventType.Repaint)
            return;

        var locked = Cursor.lockState == CursorLockMode.Locked;
        var previousColor = GUI.color;
        if (locked)
        {
            var x = Screen.width * .5f;
            var y = Screen.height * .5f;
            GUI.color = attachedAnchor != null || targetAnchor != null ? ReadyColor : Color.white;
            GUI.DrawTexture(new Rect(x - 6f, y - 1f, 12f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y - 6f, 2f, 12f), Texture2D.whiteTexture);
        }

        var hint = locked ? "WASD Lari   |   Spasi Lompat   |   Tahan klik kanan Kait   |   R Reset" : "Klik kiri untuk lanjut";
        controlLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        controlLabel.normal.textColor = Color.white;
        var width = controlLabel.CalcSize(new GUIContent(hint)).x + 20f;
        var bounds = new Rect(16f, Screen.height - 43f, width, 27f);
        GUI.color = new Color(0f, 0f, 0f, .65f);
        GUI.DrawTexture(bounds, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(bounds.x + 10f, bounds.y, width - 10f, bounds.height), hint, controlLabel);
        GUI.color = previousColor;
    }
}
