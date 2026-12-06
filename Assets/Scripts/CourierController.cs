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
    [Tooltip("Visual tali 3D. Kalau kosong, pakai LineRenderer 'rope' sebagai cadangan.")]
    [SerializeField] private CourierRopePhysics ropePhysics;
    [SerializeField] private Transform ropeOrigin;
    public Vector3 RopeOriginPosition => ropeOrigin != null ? ropeOrigin.position : transform.position + Vector3.up * .42f;

    [Header("Movement")]
    [SerializeField, Min(1f)] private float runSpeed = 9.5f;
    [SerializeField, Min(1f)] private float groundAcceleration = 48f;
    [SerializeField, Min(1f)] private float jumpSpeed = 6.8f;
    [SerializeField, Min(1f)] private float swingAcceleration = 14f;
    [SerializeField, Min(1f)] private float swingRange = 34f;

    [Header("Auto Target")]
    [Tooltip("Anchor harus minimal setinggi ini di atas badan.")]
    [SerializeField, Min(0f)] private float minAnchorHeight = 3f;
    [Tooltip("Seberapa jauh dari arah kamera anchor masih boleh dipilih. .5 = sekitar 60 derajat.")]
    [SerializeField, Range(-1f, 1f)] private float minCameraAlign = .5f;
    [Tooltip("Jarak tali yang paling disukai.")]
    [SerializeField, Min(1f)] private float idealAnchorDistance = 18f;
    [Tooltip("Bobot: searah kamera, searah gerak, tinggi anchor, jarak ideal.")]
    [SerializeField] private float cameraWeight = .4f;
    [SerializeField] private float moveWeight = .3f;
    [SerializeField] private float heightWeight = .2f;
    [SerializeField] private float distanceWeight = .1f;

    [Header("Manual Aim (kait sesuai crosshair)")]
    [Tooltip("Kalau aktif, permukaan yang dibidik crosshair diutamakan. Kalau tidak kena apa-apa, pakai Auto Target.")]
    [SerializeField] private bool manualAim = true;
    [Tooltip("Layer yang boleh dikaiti lewat bidikan.")]
    [SerializeField] private LayerMask aimMask = Physics.DefaultRaycastLayers;
    [Tooltip("Radius bidikan. Lebih besar = lebih mudah kena.")]
    [SerializeField, Min(0f)] private float aimRadius = .6f;
    [Tooltip("Radius bidikan kedua (aim assist) kalau bidikan utama tidak kena apa-apa.")]
    [SerializeField, Min(0f)] private float aimAssistRadius = 2.5f;
    [Tooltip("Saat dekat tanah: titik kait minimal setinggi ini di atas badan.")]
    [SerializeField] private float minRiseNearGround = 2.5f;
    [Tooltip("Saat sudah tinggi: titik kait boleh sedikit di bawah badan (nilai negatif), supaya dinding gedung di samping tetap bisa dikait.")]
    [SerializeField] private float minRiseWhenHigh = -1.5f;
    [Tooltip("Badan dianggap 'tinggi' kalau jaraknya ke tanah di bawah lebih dari ini.")]
    [SerializeField, Min(0f)] private float highAltitude = 8f;
    [Tooltip("Titik bidikan minimal setinggi ini dari apa pun di bawahnya. Mencegah tali menempel ke kotak rendah atau tanah.")]
    [SerializeField, Min(0f)] private float minHookHeightAboveGround = 4f;
    [Tooltip("Tolak permukaan datar menghadap ke atas (lantai, jalan, atap kotak).")]
    [SerializeField] private bool rejectFloorSurfaces = true;
    [Tooltip("Warna crosshair saat mengait ke titik bidikan (manual).")]
    [SerializeField] private Color manualAimColor = new(1f, .85f, .3f);

    [Header("Swing Feel")]
    [Tooltip("Saat mengait, kecepatan yang menjauhi tali dibelokkan jadi kecepatan ayunan, bukan dihentikan. 1 = tidak ada yang hilang.")]
    [SerializeField, Range(0f, 1f)] private float momentumKeep = .95f;
    [Tooltip("Dorongan ke arah kamera saat tali menempel.")]
    [SerializeField, Min(0f)] private float attachBoost = 3f;
    [Tooltip("Kecepatan ayunan minimum ke depan sesaat setelah mengait.")]
    [SerializeField, Min(0f)] private float minSwingStartSpeed = 10f;
    [Tooltip("Tarikan kecil ke arah titik kait saat menempel (rasa 'ditarik web').")]
    [SerializeField, Min(0f)] private float attachPull = 3f;
    [Tooltip("Gravitasi saat berayun turun. Besar = turun cepat dan bertenaga.")]
    [SerializeField, Min(.5f)] private float downswingGravity = 2f;
    [Tooltip("Gravitasi saat berayun naik. Kecil = naik lebih jauh dan terasa melayang di puncak.")]
    [SerializeField, Min(.5f)] private float upswingGravity = 1.1f;
    [Tooltip("Dorongan tambahan di titik terendah ayunan.")]
    [SerializeField, Min(0f)] private float bottomBoost = 5f;
    [Tooltip("Panjang tali awal = jarak x nilai ini.")]
    [SerializeField, Range(.4f, 1f)] private float ropeShortenFactor = .9f;
    [Tooltip("Jarak minimal badan dari tanah di titik terendah ayunan. Tali dipendekkan otomatis supaya tidak menyeret di jalan.")]
    [SerializeField, Min(0f)] private float groundClearance = 1.8f;
    [SerializeField, Min(.5f)] private float minRopeLength = 3f;
    [Tooltip("Kecepatan tali ditarik ke panjang targetnya. Cukup cepat supaya badan terangkat dari tanah.")]
    [SerializeField, Min(.1f)] private float ropeReelInSpeed = 15f;
    [Tooltip("Tarikan awal ke titik kait per meter tali yang perlu dipendekkan. Ini yang mengangkat badan saat mengait dari tempat rendah.")]
    [SerializeField, Min(0f)] private float zipStrength = .8f;
    [SerializeField, Min(0f)] private float maxZipSpeed = 10f;
    [Tooltip("Kecepatan ke atas minimum saat mengait dari tanah.")]
    [SerializeField, Min(0f)] private float groundLaunchSpeed = 9f;
    [Tooltip("Gaya angkat ke arah titik kait kalau badan menyentuh tanah saat berayun.")]
    [SerializeField, Min(0f)] private float groundLiftAssist = 40f;
    [Tooltip("Lepas otomatis di puncak ayunan depan, lalu kalau klik kanan masih ditahan langsung mengait ke titik berikutnya.")]
    [SerializeField] private bool autoReleaseAtTop = false;
    [Tooltip("Seberapa tinggi (0 = titik terendah, 1 = sejajar titik kait) sebelum lepas otomatis.")]
    [SerializeField, Range(.2f, 1f)] private float autoReleaseHeight = .75f;
    [Tooltip("Jeda sebelum boleh mengait lagi setelah lepas otomatis.")]
    [SerializeField, Min(0f)] private float regrabDelay = .15f;

    [Header("Rope Physics (rasa tali)")]
    [Tooltip("Kekuatan pegas tali saat tegang. Kecil = lebih lentur, besar = lebih kaku. 0 = kaku total.")]
    [SerializeField, Min(0f)] private float ropeSpring = 150f;
    [Tooltip("Peredam pegas tali, supaya tidak memantul-mantul.")]
    [SerializeField, Min(0f)] private float ropeStretchDamper = 4f;
    [Tooltip("Tali sedikit kendur saat baru menempel, jadi tidak langsung menyentak.")]
    [SerializeField, Min(0f)] private float ropeSlack = 1f;
    [Tooltip("Izinkan target otomatis memilih anchor di belakang arah gerak. Mati = tidak ada tarikan ke belakang.")]
    [SerializeField] private bool allowBackwardAnchors = false;

    [Header("Speed Limit (batas kecepatan)")]
    [Tooltip("Di atas kecepatan ini, dorongan tambahan (WASD, bottom boost) berhenti. Gravitasi tetap bekerja, jadi ayunan tetap alami.")]
    [SerializeField, Min(1f)] private float swingSpeedCap = 20f;
    [Tooltip("Batas keras saat berayun. Hanya untuk mencegah kecepatan tak wajar.")]
    [SerializeField, Min(1f)] private float swingHardCap = 34f;
    [Tooltip("Kecepatan horizontal maksimum di udara (habis lepas web, lompat, dash).")]
    [SerializeField, Min(1f)] private float airSpeedCap = 18f;
    [Tooltip("Kecepatan jatuh maksimum.")]
    [SerializeField, Min(1f)] private float maxFallSpeed = 30f;
    [Tooltip("Seberapa cepat kecepatan di udara diturunkan ke Air Speed Cap (m/s per detik). Kecil = momentum habis lepas web terbawa lebih lama.")]
    [SerializeField, Min(1f)] private float airCapDeceleration = 8f;

    [Header("Steering (belok saat berayun & di udara)")]
    [Tooltip("Kecepatan belok saat berayun, derajat per detik.")]
    [SerializeField, Min(0f)] private float swingTurnRate = 110f;
    [Tooltip("Kecepatan belok saat di udara (habis lepas web, lompat, dash), derajat per detik.")]
    [SerializeField, Min(0f)] private float airTurnRate = 160f;
    [Tooltip("Belok hanya aktif kalau kecepatan horizontal di atas ini.")]
    [SerializeField, Min(0f)] private float minSteerSpeed = 3f;

    [Header("Camera Smoothing")]
    [Tooltip("Makin besar, kamera makin ketat mengikuti badan.")]
    [SerializeField, Min(1f)] private float cameraFollowSharpness = 18f;
    [Tooltip("Kemiringan kamera maksimum saat berayun ke samping (derajat).")]
    [SerializeField, Min(0f)] private float maxCameraRoll = 7f;
    [SerializeField, Min(0f)] private float rollPerSpeed = .35f;

    [Header("Release")]
    [Tooltip("Tambahan kecepatan searah gerak saat tali dilepas.")]
    [SerializeField, Min(0f)] private float releaseBoost = 3f;
    [Tooltip("Kecepatan ke atas minimum saat lepas dengan Spasi.")]
    [SerializeField, Min(0f)] private float swingJumpSpeed = 8f;

    [Header("Dash")]
    [Tooltip("Kecepatan dash. Kalau sudah lebih cepat dari ini (misal habis berayun), kecepatanmu dipertahankan.")]
    [SerializeField, Min(1f)] private float dashPower = 26f;
    [Tooltip("Tambahan kecepatan di atas kecepatanmu sekarang. Dash selalu lebih cepat dari sebelum dash, ke arah mana pun.")]
    [SerializeField, Min(0f)] private float dashMomentumBonus = 6f;
    [Tooltip("Kecepatan dash paling tinggi, supaya dash berulang tidak membuat kecepatan tak wajar.")]
    [SerializeField, Min(1f)] private float dashMaxSpeed = 38f;
    [Tooltip("FOV melebar sesaat selama dash, supaya dash terasa bertenaga.")]
    [SerializeField, Min(0f)] private float dashFovKick = 8f;
    [Tooltip("Lama dash dalam detik. Selama dash, gravitasi diabaikan.")]
    [SerializeField, Min(.01f)] private float dashTime = .22f;
    [Tooltip("Jeda sebelum bisa dash lagi.")]
    [SerializeField, Min(0f)] private float dashCooldown = .6f;
    [Tooltip("Jumlah dash di udara sebelum menyentuh tanah atau mengait lagi.")]
    [SerializeField, Min(0)] private int maxAirDashes = 1;

    [Header("Camera FOV")]
    [SerializeField] private float baseFov = 62f;
    [SerializeField] private float maxFov = 76f;
    [Tooltip("FOV mulai melebar di kecepatan ini.")]
    [SerializeField, Min(0f)] private float fovMinSpeed = 10f;
    [SerializeField, Min(.1f)] private float fovSmoothing = 6f;

    [Header("Speed Lines")]
    [SerializeField, Min(1f)] private float speedLinesStart = 18f;
    [SerializeField, Min(1f)] private float speedLinesFull = 32f;
    [SerializeField, Range(0f, 1f)] private float speedLinesOpacity = .65f;
    [SerializeField, Min(0f)] private float speedLinesPulseSpeed = 2.5f;
    [SerializeField, Range(0f, .2f)] private float speedLinesTravel = .07f;
    private float speedLinesAlpha;
    private Material speedLinesMaterial;

    [Header("Rope Visual")]
    [Tooltip("Lama animasi tali meluncur ke anchor (detik).")]
    [SerializeField, Min(.01f)] private float ropeShootTime = .1f;

    private const int WorldMask = Physics.DefaultRaycastLayers;
    private const float SpawnYaw = 65f;
    private const float SpawnPitch = -14f;
    private const float SpawnHeight = 1.22f;
    private static readonly Color ReadyColor = new(.40f, 1f, .89f);

    private Rigidbody body;
    private ConfigurableJoint swingJoint;
    private InputActionAsset playerInput;
    private InputAction move;
    private InputAction look;
    private InputAction jump;
    private InputAction swing;
    private InputAction dash;
    private readonly RaycastHit[] aimHits = new RaycastHit[16];

    // Titik kait disimpan sebagai posisi, supaya bisa berasal dari anchor (otomatis)
    // atau dari permukaan gedung yang dibidik (manual).
    private bool hooked;
    private Vector3 hookPoint;
    private bool hasTarget;
    private bool targetIsManual;
    private bool hookedManual;
    private Vector3 targetPoint;
    // Anchor otomatis punya Transform sendiri. Titik bidikan manual memakai satu Transform
    // tersembunyi yang dipindah ke titik itu, karena CourierRopePhysics butuh Transform.
    private Transform targetTransform;
    private Transform manualAnchor;
    private Vector2 movement;
    private bool jumpQueued;
    private bool swingHeld;
    private bool waitSwingRelease;
    private float regrabTimer;
    private Vector3 smoothedPivot;
    private float cameraRoll;
    private bool snapCamera = true;
    private bool dashQueued;
    private float dashTimer;
    private float dashCooldownTimer;
    private float dashCurrentSpeed;
    private int airDashesLeft;
    private Vector3 dashDirection;
    private float yaw;
    private float pitch;
    private float targetRopeLength;
    private float ropeProgress;
    private GUIStyle controlLabel;
    public bool IsSwinging => hooked;
    public bool HasSwingTarget => hasTarget;
    public float LookSensitivity { get; set; } = 1f;
    public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;
    private float actionLockUntil;
    public void LockForAction(float seconds) { actionLockUntil = Time.time + seconds; }
    public void ResetPosition() { if (body != null) ResetCourier(); }
    private bool GameplayActive => CourierGameFlow.Instance == null || CourierGameFlow.Instance.IsPlaying;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        // Interpolasi membuat gerak badan halus di layar walaupun fisika jalan di FixedUpdate.
        // Ini penyebab utama kamera/karakter terlihat patah-patah.
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        swingJoint = GetComponent<ConfigurableJoint>();
        if (ropePhysics == null)
            ropePhysics = GetComponent<CourierRopePhysics>();
        manualAnchor = new GameObject("Manual Swing Anchor (runtime)").transform;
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
        dash = map.AddAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
        dash.AddBinding("<Gamepad>/buttonEast");
    }

    private void OnEnable()
    {
        playerInput.Enable();
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Start()
    {
        followCamera.fieldOfView = baseFov;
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
        if (manualAnchor != null)
            Destroy(manualAnchor.gameObject);
        if (speedLinesMaterial != null)
        {
            if (Application.isPlaying) Destroy(speedLinesMaterial);
            else DestroyImmediate(speedLinesMaterial);
        }
    }

    private void Update()
    {
        if (!GameplayActive) { movement = Vector2.zero; jumpQueued = false; dashQueued = false; return; }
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
            dashQueued = false;
            swingHeld = false;
            hasTarget = false;
            return;
        }

        movement = Time.time < actionLockUntil ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        var mouseDelta = look.ReadValue<Vector2>();
        var sensitivity = look.activeControl?.device is Gamepad ? 150f * Time.deltaTime : .14f;
        yaw = Mathf.Repeat(yaw + mouseDelta.x * sensitivity * LookSensitivity, 360f);
        pitch = Mathf.Clamp(pitch - mouseDelta.y * sensitivity * LookSensitivity, -62f, 65f);
        jumpQueued |= jump.WasPressedThisFrame();
        dashQueued |= dash.WasPressedThisFrame();
        swingHeld = swing.IsPressed();
        if (swing.WasPressedThisFrame()) CourierAudio.Instance?.PlaySwingLaunch();
    }

    private void FixedUpdate()
    {
        if (!GameplayActive) return;
        var grounded = body.linearVelocity.y <= 1f && Physics.SphereCast(
            body.position, .34f, Vector3.down, out var ground, .85f,
            WorldMask, QueryTriggerInteraction.Ignore) && ground.normal.y > .65f;

        // Setelah lepas dengan Spasi, klik kanan harus dilepas dulu sebelum bisa mengait lagi.
        // Tanpa ini, tali langsung menempel lagi karena klik kanan masih ditahan.
        if (!swingHeld)
            waitSwingRelease = false;

        regrabTimer = Mathf.Max(0f, regrabTimer - Time.fixedDeltaTime);

        if (hooked && (!swingHeld || jumpQueued))
        {
            var swingJumped = jumpQueued;
            ReleaseSwing();
            ApplyReleaseBoost(swingJumped);
            if (swingJumped)
                waitSwingRelease = true;
            jumpQueued = false;
        }
        else if (swingHeld && !waitSwingRelease && regrabTimer <= 0f && !hooked && hasTarget)
        {
            AttachSwing(targetPoint, targetTransform, grounded);
        }

        var direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(movement.x, 0f, movement.y);

        // Jatah dash udara diisi ulang saat menyentuh tanah atau saat mengait,
        // jadi pola "berayun -> lepas -> dash" selalu bisa dipakai.
        if (grounded || hooked)
            airDashesLeft = maxAirDashes;
        dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.fixedDeltaTime);

        // Lompat saat dash di darat langsung membatalkan dash supaya lompatannya tetap jalan.
        if (dashTimer > 0f && grounded && jumpQueued)
            dashTimer = 0f;

        if (dashQueued && !hooked && dashCooldownTimer <= 0f && (grounded || airDashesLeft > 0))
            StartDash(direction, grounded);

        // Belok: arah kecepatan diputar pelan ke arah WASD (relatif kamera), besar kecepatan tetap.
        // W = ikuti arah kamera, A/D = belok kiri/kanan. Tidak aktif saat dash atau di tanah.
        if (!grounded && dashTimer <= 0f)
            Steer(direction, hooked ? swingTurnRate : airTurnRate);

        var velocity = body.linearVelocity;

        if (dashTimer > 0f && !hooked)
        {
            // Selama dash: kecepatan horizontal dikunci dan badan tidak jatuh.
            dashTimer -= Time.fixedDeltaTime;
            body.linearVelocity = dashDirection * dashCurrentSpeed;
        }
        else if (hooked)
        {
            var limit = swingJoint.linearLimit;
            if (limit.limit > targetRopeLength)
            {
                limit.limit = Mathf.MoveTowards(limit.limit, targetRopeLength, ropeReelInSpeed * Time.fixedDeltaTime);
                swingJoint.linearLimit = limit;
            }
            if (ropePhysics != null)
            {
                ropePhysics.SetTargetRopeLimit(limit.limit);
            }

            // radial = arah tali, dari badan ke titik kait.
            var radial = (hookPoint - body.position).normalized;
            var belowMax = velocity.sqrMagnitude < swingSpeedCap * swingSpeedCap;

            // Gravitasi ekstra: ayunan turun lebih cepat, jadi terasa bertenaga, tidak melayang.
            // Gravitasi berbeda untuk turun dan naik: turun cepat, naik lebih jauh.
            // Ini yang membuat ayunan terasa "ngayun", bukan lambat merata.
            var swingGravity = velocity.y < 0f ? downswingGravity : upswingGravity;
            body.AddForce(Physics.gravity * (swingGravity - 1f), ForceMode.Acceleration);

            // Kalau badan menyentuh tanah saat berayun, angkat ke arah titik kait supaya tidak terseret.
            if (grounded)
                body.AddForce(radial * groundLiftAssist, ForceMode.Acceleration);

            // Dorongan di titik terendah ayunan (radial menghadap ke atas = badan tepat di bawah titik kait).
            var low01 = Mathf.Clamp01(Vector3.Dot(radial, Vector3.up));
            var tangent = Vector3.ProjectOnPlane(velocity, radial);
            if (belowMax && tangent.sqrMagnitude > 1f)
                body.AddForce(tangent.normalized * (bottomBoost * low01 * low01), ForceMode.Acceleration);

            var drive = Vector3.ProjectOnPlane(direction, radial);
            if (belowMax || Vector3.Dot(velocity, drive) < 0f)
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

        // Batas kecepatan halus: kalau terlalu cepat, kecepatan diturunkan pelan-pelan ke batas.
        if (dashTimer <= 0f && !grounded)
            ApplySpeedCap();

        jumpQueued = false;
        dashQueued = false;
    }

    private void ApplySpeedCap()
    {
        var velocity = body.linearVelocity;
        var step = airCapDeceleration * Time.fixedDeltaTime;

        if (hooked)
        {
            // Saat berayun, kecepatan dari gravitasi tidak dipotong (seperti bandul sungguhan).
            // Hanya batas keras untuk mencegah kecepatan tak wajar.
            var speed = velocity.magnitude;
            if (speed > swingHardCap)
                velocity *= Mathf.MoveTowards(speed, swingHardCap, 40f * Time.fixedDeltaTime) / speed;
        }
        else
        {
            // Di udara: batasi kecepatan horizontal saja, supaya lompat dan jatuh tetap terasa normal.
            var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
            var flatSpeed = flat.magnitude;
            if (flatSpeed > airSpeedCap)
                flat *= Mathf.MoveTowards(flatSpeed, airSpeedCap, step) / flatSpeed;
            velocity = flat + Vector3.up * Mathf.Max(velocity.y, -maxFallSpeed);
        }

        body.linearVelocity = velocity;
    }

    private void StartDash(Vector3 inputDirection, bool grounded)
    {
        // Arah dash: arah WASD. Kalau tidak menekan apa-apa, ke arah kamera.
        var cameraForward = Vector3.ProjectOnPlane(followCamera.transform.forward, Vector3.up).normalized;
        dashDirection = inputDirection.sqrMagnitude > .01f ? inputDirection.normalized : cameraForward;

        // Momentum tidak hilang saat ganti arah: seluruh kecepatan horizontal sekarang
        // dibelokkan ke arah dash, lalu ditambah bonus. Minimal sebesar dashPower.
        var currentSpeed = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude;
        dashCurrentSpeed = Mathf.Min(dashMaxSpeed, Mathf.Max(dashPower, currentSpeed + dashMomentumBonus));

        dashTimer = dashTime;
        dashCooldownTimer = dashCooldown;
        if (!grounded)
            airDashesLeft--;
    }

    private void Steer(Vector3 desired, float turnRate)
    {
        var input = desired.magnitude;
        if (input < .1f)
            return;

        var velocity = body.linearVelocity;
        var flat = Vector3.ProjectOnPlane(velocity, Vector3.up);
        var speed = flat.magnitude;
        if (speed < minSteerSpeed)
            return;

        // Tombol S (arah berlawanan) tidak memutar balik, biar jadi rem lewat gaya biasa.
        var want = desired / input;
        if (Vector3.Dot(flat / speed, want) < -.5f)
            return;

        var maxRadians = turnRate * Mathf.Deg2Rad * input * Time.fixedDeltaTime;
        var turned = Vector3.RotateTowards(flat, want * speed, maxRadians, 0f);
        var newVelocity = turned + Vector3.up * velocity.y;

        // Saat tali tegang, kecepatan harus tetap tegak lurus tali supaya joint tidak menghentak.
        if (hooked)
        {
            var toHook = hookPoint - body.position;
            if (toHook.magnitude >= swingJoint.linearLimit.limit - .2f)
            {
                var magnitude = newVelocity.magnitude;
                var tangent = Vector3.ProjectOnPlane(newVelocity, toHook.normalized);
                if (tangent.sqrMagnitude > .01f)
                    newVelocity = tangent.normalized * magnitude;
            }
        }

        body.linearVelocity = newVelocity;
    }

    // True kalau badan sudah melewati bawah titik kait, sedang naik, dan cukup tinggi di depan.
    private bool ReachedSwingTop()
    {
        var velocity = body.linearVelocity;
        if (velocity.y <= 0f)
            return false;

        var ropeLength = Mathf.Max(.1f, swingJoint.linearLimit.limit);
        var height01 = (body.position.y - (hookPoint.y - ropeLength)) / ropeLength;
        var flatVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        var flatToHook = Vector3.ProjectOnPlane(hookPoint - body.position, Vector3.up);
        return height01 > autoReleaseHeight
            && flatVelocity.sqrMagnitude > 25f
            && Vector3.Dot(flatVelocity, flatToHook) < 0f;
    }

    private void ApplyReleaseBoost(bool swingJumped)
    {
        var velocity = body.linearVelocity;
        if (velocity.sqrMagnitude > .01f)
            velocity += velocity.normalized * releaseBoost;
        if (swingJumped)
            velocity.y = Mathf.Max(velocity.y, swingJumpSpeed);
        body.linearVelocity = velocity;
    }

    private void LateUpdate()
    {
        if (!GameplayActive) return;
        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        var targetPivot = transform.position + Vector3.up * 1.36f;
        smoothedPivot = snapCamera
            ? targetPivot
            : Vector3.Lerp(smoothedPivot, targetPivot, 1f - Mathf.Exp(-cameraFollowSharpness * Time.deltaTime));
        snapCamera = false;
        var pivot = smoothedPivot;

        // Kamera sedikit miring mengikuti arah ayunan ke samping.
        var lateral = Vector3.Dot(body.linearVelocity, rotation * Vector3.right);
        var targetRoll = hooked ? Mathf.Clamp(-lateral * rollPerSpeed, -maxCameraRoll, maxCameraRoll) : 0f;
        cameraRoll = Mathf.Lerp(cameraRoll, targetRoll, 1f - Mathf.Exp(-5f * Time.deltaTime));
        var offset = rotation * new Vector3(.88f, .82f, -6.5f);
        var back = offset.normalized;
        var distance = offset.magnitude;
        if (Physics.SphereCast(pivot, .22f, back, out var hit, distance, WorldMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(.42f, hit.distance - .10f);

        followCamera.transform.SetPositionAndRotation(pivot + back * distance, rotation * Quaternion.Euler(0f, 0f, cameraRoll));

        // FOV melebar saat kencang, dihaluskan supaya tidak patah-patah.
        var speed01 = Mathf.InverseLerp(fovMinSpeed, swingHardCap, body.linearVelocity.magnitude);
        var targetFov = Mathf.Lerp(baseFov, maxFov, speed01) + (dashTimer > 0f ? dashFovKick : 0f);
        followCamera.fieldOfView = Mathf.Lerp(followCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSmoothing * Time.deltaTime));
        var speedLinesTarget = Mathf.InverseLerp(speedLinesStart, speedLinesFull, body.linearVelocity.magnitude);
        speedLinesAlpha = Mathf.Lerp(speedLinesAlpha, speedLinesTarget, 1f - Mathf.Exp(-4f * Time.deltaTime));

        if (Cursor.lockState == CursorLockMode.Locked && !hooked)
        {
            // Prioritas: titik yang dibidik crosshair. Kalau tidak ada, pakai anchor otomatis.
            targetIsManual = manualAim && FindAimPoint(out targetPoint);
            hasTarget = targetIsManual;
            targetTransform = null;
            if (!hasTarget)
            {
                var anchor = FindTarget();
                hasTarget = anchor != null;
                if (hasTarget)
                {
                    targetPoint = anchor.position;
                    targetTransform = anchor;
                }
            }
        }

        // Animasi LineRenderer hanya dipakai kalau tidak ada CourierRopePhysics
        // (CourierRopePhysics punya animasi tembak sendiri).
        if (hooked && ropePhysics == null && rope != null)
        {
            // Tali meluncur dari tangan ke anchor. Fisikanya sudah aktif, ini hanya visual.
            ropeProgress = Mathf.MoveTowards(ropeProgress, 1f, Time.deltaTime / ropeShootTime);
            var hand = RopeOriginPosition;
            var eased = 1f - (1f - ropeProgress) * (1f - ropeProgress);
            rope.SetPosition(0, hand);
            rope.SetPosition(1, Vector3.Lerp(hand, hookPoint, eased));
        }
    }

    // Auto-target: pilih anchor yang kira-kira di depan kamera, searah gerak,
    // cukup tinggi, dan jaraknya mendekati ideal. Pemain tidak perlu membidik tepat.
    private Transform FindTarget()
    {
        var eye = transform.position + Vector3.up * .42f;
        var cameraTransform = followCamera.transform;
        var heading = body.linearVelocity.sqrMagnitude > 4f ? body.linearVelocity : cameraTransform.forward;
        var flatHeading = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
        var bestScore = float.NegativeInfinity;
        Transform best = null;
        // Saat sudah tinggi, anchor yang sedikit di bawah badan juga boleh dipilih.
        var minRise = Mathf.Min(minAnchorHeight, RequiredRise());
        foreach (var anchor in swingAnchors)
        {
            if (anchor == null)
                continue;

            var toAnchor = anchor.position - eye;
            var distance = toAnchor.magnitude;
            if (distance < 2f || distance > swingRange || toAnchor.y < minRise)
                continue;

            var dir = toAnchor / distance;
            var camAlign = Vector3.Dot(cameraTransform.forward, dir);
            if (camAlign < minCameraAlign)
                continue;

            var moveAlign = Vector3.Dot(flatHeading, Vector3.ProjectOnPlane(dir, Vector3.up).normalized);
            // Saat sudah melaju, jangan pilih anchor di belakang: itu yang membuat badan tertarik ke belakang.
            if (!allowBackwardAnchors && body.linearVelocity.sqrMagnitude > 36f && moveAlign < -.1f)
                continue;
            var height01 = Mathf.Clamp01(toAnchor.y / 15f);
            var distScore = 1f - Mathf.Abs(distance - idealAnchorDistance) / swingRange;
            var score = camAlign * cameraWeight + moveAlign * moveWeight + height01 * heightWeight + distScore * distanceWeight;
            if (score <= bestScore)
                continue;

            // Linecast paling mahal, jadi dicek terakhir dan hanya untuk kandidat yang lebih baik.
            if (Physics.Linecast(eye, anchor.position, WorldMask, QueryTriggerInteraction.Ignore))
                continue;

            bestScore = score;
            best = anchor;
        }

        return best;
    }

    // Jarak badan ke tanah/objek di bawahnya. Dipakai untuk menentukan aturan tinggi titik kait.
    private float Altitude()
    {
        return Physics.Raycast(body.position, Vector3.down, out var groundHit, 300f, WorldMask, QueryTriggerInteraction.Ignore)
            ? groundHit.distance
            : 300f;
    }

    // Tinggi minimum titik kait relatif ke badan: ketat saat dekat tanah, longgar saat sudah tinggi.
    private float RequiredRise()
    {
        return Altitude() > highAltitude ? minRiseWhenHigh : minRiseNearGround;
    }

    // Manual aim: tembakkan bola dari tengah layar (kamera) ke depan dan ambil permukaan
    // terdekat yang layak. Kalau tidak ada, coba lagi dengan bola lebih besar (aim assist).
    private bool FindAimPoint(out Vector3 point)
    {
        var requiredRise = RequiredRise();
        return FindAimPoint(aimRadius, requiredRise, out point)
            || (aimAssistRadius > aimRadius && FindAimPoint(aimAssistRadius, requiredRise, out point));
    }

    private bool FindAimPoint(float radius, float requiredRise, out Vector3 point)
    {
        point = default;
        var eye = transform.position + Vector3.up * .42f;
        var cameraTransform = followCamera.transform;
        var origin = cameraTransform.position;
        var maxDistance = swingRange + Vector3.Distance(origin, eye);
        var count = Physics.SphereCastNonAlloc(origin, radius, cameraTransform.forward, aimHits, maxDistance,
            aimMask, QueryTriggerInteraction.Ignore);

        var nearest = float.PositiveInfinity;
        for (var i = 0; i < count; i++)
        {
            var hit = aimHits[i];
            // Lewati badan sendiri, hasil yang sudah bertumpuk di awal cast, dan yang lebih jauh dari kandidat terbaik.
            if (hit.rigidbody == body || hit.distance <= 0f || hit.distance >= nearest)
                continue;

            var fromEye = hit.point - eye;
            var reach = fromEye.magnitude;
            if (reach < 2f || reach > swingRange || fromEye.y < requiredRise)
                continue;

            // Lantai, jalan, dan bagian atas kotak tidak dipakai sebagai titik kait.
            if (rejectFloorSurfaces && hit.normal.y > .7f)
                continue;

            // Titik harus cukup tinggi dari apa pun di bawahnya (tanah, kotak, pagar).
            var probe = hit.point + hit.normal * .3f;
            if (minHookHeightAboveGround > 0f && Physics.Raycast(probe, Vector3.down, minHookHeightAboveGround, aimMask, QueryTriggerInteraction.Ignore))
                continue;

            // Pastikan tidak ada penghalang antara badan dan titik bidikan.
            if (Physics.Linecast(eye, hit.point - fromEye / reach * .25f, aimMask, QueryTriggerInteraction.Ignore))
                continue;

            nearest = hit.distance;
            point = hit.point;
        }

        return nearest < float.PositiveInfinity;
    }

    private void AttachSwing(Vector3 point, Transform anchorTransform, bool fromGround)
    {
        hooked = true;
        hookPoint = point;
        dashTimer = 0f;
        hookedManual = targetIsManual;
        var offset = point - body.position;
        var distance = offset.magnitude;
        var ropeDir = offset / Mathf.Max(.01f, distance);

        // Panjang tali: sedikit lebih pendek dari jarak, tapi juga dibatasi supaya
        // titik terendah ayunan tetap groundClearance di atas tanah.
        var desired = distance * ropeShortenFactor;
        var probe = point - Vector3.ProjectOnPlane(ropeDir, Vector3.up).normalized * .5f;
        if (Physics.Raycast(probe, Vector3.down, out var groundHit, 400f, WorldMask, QueryTriggerInteraction.Ignore))
            desired = Mathf.Min(desired, point.y - groundHit.point.y - groundClearance);
        targetRopeLength = Mathf.Max(minRopeLength, desired);

        swingJoint.connectedAnchor = point;
        // Tali mulai sedikit kendur (ropeSlack), lalu memendek pelan ke targetRopeLength.
        // Pegas pada batas membuat tali "lentur" saat menahan, bukan seperti batang kaku.
        swingJoint.linearLimit = new SoftJointLimit { limit = distance + ropeSlack, contactDistance = .12f };
        swingJoint.linearLimitSpring = new SoftJointLimitSpring
        {
            spring = ropeSpring * body.mass,
            damper = ropeStretchDamper * body.mass,
        };
        SetJointMotion(ConfigurableJointMotion.Limited);

        var velocity = body.linearVelocity;

        // 1. Jaga momentum: kecepatan yang menjauhi titik kait dibelokkan
        //    jadi kecepatan ayunan, bukan dihentikan mendadak oleh tali.
        if (Vector3.Dot(velocity, ropeDir) < 0f)
        {
            var tangent = Vector3.ProjectOnPlane(velocity, ropeDir);
            if (tangent.sqrMagnitude > .01f)
                velocity = tangent.normalized * (velocity.magnitude * momentumKeep);
        }

        // 2. Dorongan ke arah kamera, sejajar lintasan ayunan.
        var cameraForward = Vector3.ProjectOnPlane(followCamera.transform.forward, Vector3.up).normalized;
        var swingForward = Vector3.ProjectOnPlane(cameraForward, ropeDir).normalized;
        velocity += swingForward * attachBoost;
        var along = Vector3.Dot(velocity, swingForward);
        if (along < minSwingStartSpeed)
            velocity += swingForward * (minSwingStartSpeed - along);

        // 3. Tarikan kecil ke titik kait, plus lontaran kalau mulai dari tanah.
        velocity += ropeDir * attachPull;

        // 4. Zip: kalau tali perlu dipendekkan banyak (misalnya mengait dari tempat rendah),
        //    tarik badan ke titik kait supaya langsung terangkat, bukan terseret di tanah.
        var excess = Mathf.Max(0f, distance - targetRopeLength);
        velocity += ropeDir * Mathf.Min(maxZipSpeed, excess * zipStrength);
        if (fromGround)
            velocity.y = Mathf.Max(velocity.y, groundLaunchSpeed);

        body.linearVelocity = velocity;

        // Visual tali.
        ropeProgress = 0f;
        var hand = RopeOriginPosition;
        if (ropePhysics != null)
        {
            if (anchorTransform == null)
            {
                manualAnchor.position = point;
                anchorTransform = manualAnchor;
            }

            if (rope != null)
                rope.enabled = false;
            ropePhysics.Attach(hand, anchorTransform, swingJoint.linearLimit.limit, body.linearVelocity);
        }
        else if (rope != null)
        {
            rope.SetPosition(0, hand);
            rope.SetPosition(1, hand);
            rope.enabled = true;
        }
    }

    private void ReleaseSwing()
    {
        hooked = false;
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
        hasTarget = false;
        targetTransform = null;
        body.position = spawn.position + Vector3.up * SpawnHeight;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        yaw = SpawnYaw;
        pitch = SpawnPitch;
        jumpQueued = false;
        swingHeld = false;
        waitSwingRelease = false;
        dashQueued = false;
        dashTimer = 0f;
        dashCooldownTimer = 0f;
        airDashesLeft = maxAirDashes;
        regrabTimer = 0f;
        cameraRoll = 0f;
        snapCamera = true;
    }

    public void CancelSwingUntilRelease()
    {
        ReleaseSwing();
        waitSwingRelease = true;
        dashTimer = 0f;
    }
    private void OnCollisionEnter(Collision collision) { StopAtWall(collision); }
    private void OnCollisionStay(Collision collision) { StopAtWall(collision); }
    private void StopAtWall(Collision collision)
    {
        foreach (var contact in collision.contacts)
        {
            if (Mathf.Abs(contact.normal.y) > .55f) continue;
            CancelSwingUntilRelease();
            var velocity = body.linearVelocity;
            float inward = Vector3.Dot(velocity, contact.normal);
            if (inward < 0f) body.linearVelocity = velocity - contact.normal * inward;
            break;
        }
    }
    private void OnGUI()
    {
        DrawSpeedLines();
        if (CourierGameFlow.Instance != null) return;
        if (Event.current.type != EventType.Repaint)
            return;

        var locked = Cursor.lockState == CursorLockMode.Locked;
        var previousColor = GUI.color;
        if (locked)
        {
            var x = Screen.width * .5f;
            var y = Screen.height * .5f;
            GUI.color = !hooked && !hasTarget ? Color.white
                : (hooked ? hookedManual : targetIsManual) ? manualAimColor : ReadyColor;
            GUI.DrawTexture(new Rect(x - 6f, y - 1f, 12f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x - 1f, y - 6f, 2f, 12f), Texture2D.whiteTexture);
        }

        var hint = locked
            ? "WASD Lari   |   Spasi Lompat   |   Tahan klik kanan Kait (tahan terus untuk berantai)   |   Spasi saat berayun Lompat   |   Shift Dash   |   R Reset"
            : "Klik kiri untuk lanjut";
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

    private void DrawSpeedLines()
    {
        if (!GameplayActive || speedLinesAlpha < .01f || Event.current.type != EventType.Repaint)
            return;

        var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
        var halfWidth = new Vector2(Screen.width * .5f, Screen.height * .5f);
        var currentSpeed = body != null ? body.linearVelocity.magnitude : 0f;
        var maxSpeed = Mathf.Max(swingHardCap, dashMaxSpeed);
        var maxSpeedStrength = Mathf.InverseLerp(speedLinesFull, maxSpeed, currentSpeed);
        var material = GetSpeedLinesMaterial();
        if (material == null || !material.SetPass(0)) return;

        GL.PushMatrix();
        GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
        GL.Begin(GL.TRIANGLES);

        // Keep the character and center of the view clear; rays occupy the outer screen band.
        for (var i = 0; i < 50; i++)
        {
            var extraRay = i >= 38;
            var rayIndex = extraRay ? i - 38 : i;
            var angle = extraRay
                ? 9.47f + rayIndex * 28.42f + Mathf.Sin(rayIndex * 6.1f) * 2f
                : (i + .5f) * 360f / 38f + Mathf.Sin(i * 8.17f) * 3.5f;
            var radians = angle * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(radians), -Mathf.Sin(radians));
            var perpendicular = new Vector2(-direction.y, direction.x);
            var edgeDistance = Mathf.Min(
                halfWidth.x / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                halfWidth.y / Mathf.Max(.001f, Mathf.Abs(direction.y)));
            var minScreenSize = Mathf.Min(Screen.width, Screen.height);
            var baseStart = .38f + .16f * Mathf.Abs(Mathf.Sin(i * 4.73f));
            var pulse = Mathf.Sin(Time.time * (speedLinesPulseSpeed + maxSpeedStrength) - rayIndex * .72f)
                * speedLinesTravel * (1f + maxSpeedStrength * .7f);
            var start = minScreenSize * Mathf.Clamp(baseStart + pulse, .28f, .68f);
            var end = edgeDistance + 10f;
            var flare = Mathf.Abs(Mathf.Sin(i * 2.91f));
            var width = minScreenSize * (i % 4 == 0 ? .018f + flare * .05f : .004f + flare * .014f)
                * (1.45f + maxSpeedStrength * .4f);
            var tip = center + direction * start;
            var outer = center + direction * end;
            var shade = i % 4 == 0 ? .94f : .78f;
            var alpha = speedLinesAlpha * speedLinesOpacity * (i % 4 == 0 ? .9f : .62f)
                * (1f + maxSpeedStrength * .18f) * (extraRay ? maxSpeedStrength : 1f);

            GL.Color(new Color(shade, shade, shade, alpha));
            GL.Vertex3(tip.x, tip.y, 0f);
            GL.Vertex3(outer.x + perpendicular.x * width, outer.y + perpendicular.y * width, 0f);
            GL.Vertex3(outer.x - perpendicular.x * width, outer.y - perpendicular.y * width, 0f);
        }

        GL.End();
        GL.PopMatrix();
    }

    private Material GetSpeedLinesMaterial()
    {
        if (speedLinesMaterial != null) return speedLinesMaterial;

        var shader = Shader.Find("Hidden/Internal-Colored");
        if (shader == null) return null;

        speedLinesMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        speedLinesMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        speedLinesMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        speedLinesMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        speedLinesMaterial.SetInt("_ZWrite", 0);
        return speedLinesMaterial;
    }

}
