using UnityEngine;

public struct MoveInput
{
    public Vector2 move;
    public bool jumpPressed, jumpHeld, runHeld, crouchHeld;
}

public class PlayerMov : MonoBehaviour
{
    public Vector3 SpawnPoint = new Vector3(0, 5, 0);

    public int sensitivity = 5;

    [Header("Speed")]
    public float walkSpeed = 15f;
    public float runSpeed = 30f;
    public float slideBoost = 45f;
    // limits horizontal and vertical speed separately, so a long fall does not eat run speed
    public float maxSpeed = 60f;

    [Header("Acceleration")]
    public float groundAccel = 150f;
    public float airAccel = 40f;
    public float stopDecel = 120f;
    public float overspeedDecel = 20f;
    public float slideDecel = 15f;

    [Header("Jump")]
    public float jumpSpeed = 10f;
    public float gravity = 20f;
    public float jumpCutGravityScale = 2f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;

    [Header("Wall")]
    public float wallRunGravityScale = 0.25f;
    public float wallJumpUp = 10f;
    public float wallJumpAway = 12f;
    public float wallCheckDistance = 0.3f;
    public float cameraTilt = 10f;

    [Header("Grapple")]
    public float grapplePull = 40f;

    private const float GRAPPLE_ROPE_RATIO = 0.8f;
    private const float CROUCH_SCALE = 0.5f;
    private const float RESPAWN_Y = -5f;
    // extra downward motion while grounded, so the controller keeps reporting floor contact
    private const float GROUND_STICK_SPEED = 2f;
    // moving away from a wall faster than this detaches from it
    private const float WALL_DETACH_SPEED = 1f;
    // a slide must start at least this much above walkSpeed
    private const float SLIDE_MIN_OVERSPEED = 0.5f;

    [Space]
    public Vector3 velocity = Vector3.zero;

    public bool IsGrounded { get; private set; }
    public bool IsSliding { get; private set; }
    public bool IsWallRunning { get; private set; }

    private CharacterController controller;
    private Transform cam;
    private Timer timer;
    private Grappling grapple;

    private Vector3 standScale;
    private float baseGravity;
    private float m_cameraX = 0f;
    private float m_cameraYaw = 0f;

    private bool crouched = false;
    private bool justLanded = false;
    private bool airJumpReady = true;
    private bool jumpCuttable = false;
    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;
    private Vector3 wallNormal;

    private bool grappling = false;
    private Vector3 grappleAnchor;
    private float ropeLength;

    private Vector3 Up => gravity < 0f ? Vector3.down : Vector3.up;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        // the default skips tiny moves, which loses floor contact and height at high frame rates
        controller.minMoveDistance = 0f;
        timer = GetComponentInChildren<Timer>();
        grapple = GetComponentInChildren<Grappling>();

        Camera childCamera = GetComponentInChildren<Camera>();
        if (childCamera != null)
        {
            cam = childCamera.transform;
            m_cameraYaw = cam.localEulerAngles.y;
        }

        standScale = transform.localScale;
        baseGravity = gravity;
    }

    // Update is called once per frame
    void Update()
    {
        Rotation();

        Tick(new MoveInput
        {
            // raw: smoothed axes would delay stopping
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
            jumpPressed = Input.GetKeyDown(KeyCode.Space),
            jumpHeld = Input.GetKey(KeyCode.Space),
            runHeld = Input.GetKey(KeyCode.LeftShift),
            crouchHeld = Input.GetKey(KeyCode.LeftControl)
        }, Time.deltaTime);

        ApplyCamera();
    }

    public void Tick(MoveInput input, float dt)
    {
        if (dt <= 0f) return;

        // other scripts move the transform, and casts and the controller must see it
        Physics.SyncTransforms();

        Vector3 up = Up;
        float rise = Vector3.Dot(velocity, up);
        Vector3 flat = velocity - up * rise;

        bool crouchStarted = UpdateCrouch(input.crouchHeld, up);
        bool onWall = FindWall(flat);

        if (IsGrounded || onWall) airJumpReady = true;
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - dt;
        jumpBufferTimer = input.jumpPressed ? jumpBuffer : jumpBufferTimer - dt;

        if (input.jumpPressed || jumpBufferTimer > 0f)
        {
            if (IsGrounded || coyoteTimer > 0f)
            {
                rise = jumpSpeed;
                LeaveGround(true);
            }
            else if (onWall)
            {
                flat = Vector3.ProjectOnPlane(flat, wallNormal) + wallNormal * wallJumpAway;
                rise = wallJumpUp;
                LeaveGround(false);
                onWall = false;
            }
            else if (input.jumpPressed && airJumpReady)
            {
                airJumpReady = false;
                rise = jumpSpeed;
                LeaveGround(true);
            }
        }

        IsWallRunning = onWall && !grappling && input.move.y > 0f;

        flat = MoveFlat(flat, input, crouchStarted, dt);
        flat = Vector3.ClampMagnitude(flat, maxSpeed);

        float gravityScale = 1f;
        if (IsWallRunning && rise <= 0f) gravityScale = wallRunGravityScale;
        else if (jumpCuttable && rise > 0f && !input.jumpHeld) gravityScale = jumpCutGravityScale;
        float fall = Mathf.Abs(gravity) * gravityScale * dt;

        velocity = flat + up * (rise - fall);
        if (grappling)
            velocity = MovementMath.Rope(velocity, grappleAnchor - transform.position, ropeLength, grapplePull, dt);

        rise = Mathf.Clamp(Vector3.Dot(velocity, up), -maxSpeed, maxSpeed);
        flat = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity, up), maxSpeed);

        // average of the speed before and after gravity: jump height does not depend on frame rate
        Vector3 motion = (flat + up * (rise + fall * 0.5f)) * dt;
        if (IsGrounded && !grappling) motion -= up * (GROUND_STICK_SPEED * dt);

        Vector3 before = transform.position;
        CollisionFlags flags = controller.Move(motion);
        ResolveContacts(flags, flat, rise, up, (transform.position - before) / dt);

        if (transform.position.y < RESPAWN_Y) Respawn();
    }

    public void StartGrapple(Vector3 anchor)
    {
        grappling = true;
        grappleAnchor = anchor;
        ropeLength = Vector3.Distance(transform.position, anchor) * GRAPPLE_ROPE_RATIO;
        IsSliding = false;
        jumpCuttable = false;
    }

    public void StopGrapple()
    {
        grappling = false;
    }

    public void Respawn()
    {
        if (grapple != null) grapple.Release();
        StopGrapple();

        velocity = Vector3.zero;
        gravity = baseGravity;
        IsGrounded = false;
        IsSliding = false;
        IsWallRunning = false;
        crouched = false;
        justLanded = false;
        airJumpReady = true;
        jumpCuttable = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;

        controller.enabled = false;
        transform.localScale = standScale;
        // keeps the facing direction and removes the roll of a gravity door
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up));
        transform.position = SpawnPoint;
        controller.enabled = true;
        Physics.SyncTransforms();

        if (timer != null) timer.ResetRun();
    }

    private void LeaveGround(bool cuttable)
    {
        IsGrounded = false;
        IsSliding = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        jumpCuttable = cuttable;
    }

    private Vector3 MoveFlat(Vector3 flat, MoveInput input, bool crouchStarted, float dt)
    {
        Vector3 wishDir = Vector3.ProjectOnPlane(
            transform.TransformDirection(new Vector3(input.move.x, 0f, input.move.y)), Vector3.up).normalized;
        float wishSpeed = input.runHeld && !crouched ? runSpeed : walkSpeed;

        if (!IsGrounded || grappling)
        {
            IsSliding = false;
            return MovementMath.Accelerate(flat, wishDir, wishSpeed, airAccel, dt);
        }

        float speed = flat.magnitude;

        // a slide starts on a crouch press or on landing crouched, and keeps its entry speed this frame
        if (crouched && (crouchStarted || justLanded) && speed > walkSpeed + SLIDE_MIN_OVERSPEED)
        {
            IsSliding = true;
            return crouchStarted ? flat.normalized * Mathf.Max(speed, slideBoost) : flat;
        }

        if (IsSliding && crouched)
        {
            flat = MovementMath.Decelerate(flat, walkSpeed, slideDecel, dt);
            IsSliding = flat.magnitude > walkSpeed + 0.01f;
            return flat;
        }
        IsSliding = false;

        // no deceleration on the landing frame, so a buffered or well-timed jump keeps all speed
        if (justLanded) return MovementMath.Accelerate(flat, wishDir, wishSpeed, groundAccel, dt);

        if (wishDir == Vector3.zero) return MovementMath.Decelerate(flat, 0f, stopDecel, dt);

        flat = MovementMath.Accelerate(flat, wishDir, wishSpeed, groundAccel, dt);
        float along = Vector3.Dot(flat, wishDir);
        Vector3 sideways = flat - wishDir * along;
        flat = wishDir * along + MovementMath.Decelerate(sideways, 0f, groundAccel, dt);
        // turning redirects speed; only steering against the velocity brakes
        if (along > 0f && flat.magnitude < speed) flat = flat.normalized * speed;

        return MovementMath.Decelerate(flat, wishSpeed, overspeedDecel, dt);
    }

    private void ResolveContacts(CollisionFlags flags, Vector3 flat, float rise, Vector3 up, Vector3 moved)
    {
        CollisionFlags floor = gravity < 0f ? CollisionFlags.Above : CollisionFlags.Below;
        CollisionFlags ceiling = gravity < 0f ? CollisionFlags.Below : CollisionFlags.Above;

        // the controller slid along the wall: keep the speed that it could really use
        if ((flags & CollisionFlags.Sides) != 0)
        {
            Vector3 movedFlat = Vector3.ProjectOnPlane(moved, up);
            if (movedFlat.sqrMagnitude < flat.sqrMagnitude) flat = movedFlat;
        }

        if ((flags & ceiling) != 0 && rise > 0f) rise = 0f;

        bool grounded = (flags & floor) != 0 && rise <= 0f;
        if (grounded) rise = 0f;
        justLanded = grounded && !IsGrounded;
        IsGrounded = grounded;
        if (grounded)
        {
            jumpCuttable = false;
            IsWallRunning = false;
        }

        velocity = flat + up * rise;
    }

    // Finds the nearest tagged wall on the left or right. Walls do not count on the ground
    // or while moving away, so one wall jump cannot repeat on the same contact.
    private bool FindWall(Vector3 flat)
    {
        if (IsGrounded) return false;

        Vector3 center = transform.TransformPoint(controller.center);
        float nearest = WorldRadius() + controller.skinWidth + wallCheckDistance;
        bool found = false;

        for (int side = -1; side <= 1; side += 2)
        {
            if (!Physics.Raycast(center, transform.right * side, out RaycastHit hit, nearest,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (!hit.collider.CompareTag("wall_x") && !hit.collider.CompareTag("wall_z")) continue;

            Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            if (Vector3.Dot(flat, normal) > WALL_DETACH_SPEED) continue;

            nearest = hit.distance;
            wallNormal = normal;
            found = true;
        }
        return found;
    }

    // Returns true on the frame the crouch starts.
    private bool UpdateCrouch(bool held, Vector3 up)
    {
        if (held == crouched) return false;
        if (!held && !CanStand(up)) return false;

        crouched = held;
        // the scale changes around the center, so move the center to keep the feet in place
        float shift = controller.height * standScale.y * (1f - CROUCH_SCALE) * 0.5f;
        transform.localScale = held ? standScale * CROUCH_SCALE : standScale;
        transform.position += up * (held ? -shift : shift);
        Physics.SyncTransforms();
        return held;
    }

    private bool CanStand(Vector3 up)
    {
        float standHeight = controller.height * standScale.y;
        float radius = WorldRadius();
        float distance = standHeight - standHeight * CROUCH_SCALE * 0.5f - radius;
        return !Physics.SphereCast(transform.TransformPoint(controller.center), radius, up, out _, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private float WorldRadius()
    {
        Vector3 scale = transform.lossyScale;
        return controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
    }

    private void Rotation()
    {
        // local Y, so the roll of a gravity door is preserved
        transform.Rotate(0, Input.GetAxis("Mouse X") / 2 * sensitivity, 0);
        m_cameraX -= Input.GetAxis("Mouse Y") / 2 * sensitivity;
        m_cameraX = Mathf.Clamp(m_cameraX, -90f, 90f);
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void ApplyCamera()
    {
        if (cam == null) return;

        // lean away from the wall
        float tilt = 0f;
        if (IsWallRunning) tilt = Vector3.Dot(wallNormal, cam.right) < 0f ? cameraTilt : -cameraTilt;
        cam.localRotation = Quaternion.Euler(m_cameraX, m_cameraYaw, tilt);
    }
}
