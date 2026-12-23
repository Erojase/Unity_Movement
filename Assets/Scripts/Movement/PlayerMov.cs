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
    public float airAccel = 80f;
    public float stopDecel = 120f;
    public float overspeedDecel = 20f;
    public float slideDecel = 15f;
    // a crouch press inside this time after a boost slides at the current speed
    public float slideBoostCooldown = 1.5f;
    // downward stick per unit of flat speed: 1 follows slopes down to 45 degrees
    public float groundStickRatio = 1f;

    [Header("Jump")]
    public float jumpSpeed = 13.2f;
    public float gravity = 35f;
    public float jumpCutGravityScale = 2f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.1f;

    [Header("Wall")]
    public float wallRunGravityScale = 0.15f;
    public float wallJumpUp = 13.2f;
    public float wallJumpAway = 12f;
    public float wallCheckDistance = 0.3f;
    public float wallRunMaxFallSpeed = 5f;
    // how fast a wall run brakes a fall that is above wallRunMaxFallSpeed
    public float wallRunFallDecel = 60f;
    public float cameraTilt = 10f;
    // seconds the camera takes to ease into a tilt
    public float cameraTiltSmoothTime = 0.15f;
    // seconds the camera takes to follow a crouch or stand
    public float crouchSmoothTime = 0.08f;

    [Header("Grapple")]
    public float grapplePull = 55f;
    public float grappleReelSpeed = 10f;
    // how fast a taut rope brakes outward speed; the rope stretches until it is gone
    public float grappleTension = 150f;

    [Header("Respawn")]
    // kill height for inverted gravity; must be above everything in the scene
    public float invertedRespawnY = 200f;

    private const float GRAPPLE_ROPE_RATIO = 0.8f;
    private const float CROUCH_SCALE = 0.5f;
    private const float RESPAWN_Y = -5f;
    // extra downward motion while grounded, so the controller keeps reporting floor contact
    private const float GROUND_STICK_SPEED = 2f;
    // moving away from a wall faster than this detaches from it
    private const float WALL_DETACH_SPEED = 1f;
    // a slide must start at least this much above walkSpeed
    private const float SLIDE_MIN_OVERSPEED = 0.5f;

    // straight directions first; the diagonals are not normalized, to clear both walls of a corner
    private static readonly Vector3[] STAND_DIRECTIONS =
    {
        new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f),
        new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(-1f, 0f, -1f)
    };

    [Space]
    public Vector3 velocity = Vector3.zero;

    public bool IsGrounded { get; private set; }
    public bool IsSliding { get; private set; }
    public bool IsWallRunning { get; private set; }

    private CharacterController controller;
    private Transform cam;
    private Camera view;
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
    private float slideBoostTimer = 0f;
    private float tilt = 0f;
    private float tiltVelocity = 0f;
    private Vector3 cameraHome;
    private float eyeOffset = 0f;
    private float eyeVelocity = 0f;
    private Vector3 wallNormal;
    private Collider wall;
    private Collider lastJumpedWall;

    private bool grappling = false;
    private Vector3 grappleAnchor;
    private float ropeLength;
    private float ropeTargetLength;

    private Vector3 Up => gravity < 0f ? Vector3.down : Vector3.up;
    private CollisionFlags FloorFlag => gravity < 0f ? CollisionFlags.Above : CollisionFlags.Below;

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
            view = childCamera;
            cam = childCamera.transform;
            m_cameraYaw = cam.localEulerAngles.y;
            cameraHome = cam.localPosition;
        }

        standScale = transform.localScale;
        baseGravity = gravity;
    }

    // Update is called once per frame
    void Update()
    {
        // before the pause check, so the menu slider previews the change
        if (view != null) view.fieldOfView = Settings.Current.fov;
        if (PauseMenu.IsOpen) return;

        Rotation();

        Tick(new MoveInput
        {
            // raw: smoothed axes would delay stopping
            move = new Vector2(Settings.Axis(GameAction.Left, GameAction.Right),
                Settings.Axis(GameAction.Back, GameAction.Forward)),
            jumpPressed = Settings.Down(GameAction.Jump),
            jumpHeld = Settings.Held(GameAction.Jump),
            runHeld = Settings.Held(GameAction.Run),
            crouchHeld = Settings.Held(GameAction.Crouch)
        }, Time.deltaTime);

        ApplyCamera(Time.deltaTime);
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

        // the last jumped wall gives no new jump of any kind, otherwise one wall could be climbed forever
        bool canWallJump = onWall && wall != lastJumpedWall;
        if (IsGrounded || canWallJump)
        {
            airJumpReady = true;
            lastJumpedWall = null;
        }
        if (rise <= 0f) jumpCuttable = false;
        slideBoostTimer -= dt;
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - dt;
        jumpBufferTimer = input.jumpPressed ? jumpBuffer : jumpBufferTimer - dt;

        if (input.jumpPressed || jumpBufferTimer > 0f)
        {
            if (IsGrounded || coyoteTimer > 0f)
            {
                rise = jumpSpeed;
                LeaveGround(true);
            }
            else if (canWallJump)
            {
                flat = Vector3.ProjectOnPlane(flat, wallNormal) + wallNormal * wallJumpAway;
                rise = wallJumpUp;
                lastJumpedWall = wall;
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

        if (IsWallRunning && rise < -wallRunMaxFallSpeed)
            rise = Mathf.MoveTowards(rise, -wallRunMaxFallSpeed, wallRunFallDecel * dt);

        float gravityScale = 1f;
        if (IsWallRunning && rise <= 0f) gravityScale = wallRunGravityScale;
        else if (jumpCuttable && rise > 0f && !input.jumpHeld) gravityScale = jumpCutGravityScale;
        float fall = Mathf.Abs(gravity) * gravityScale * dt;

        velocity = flat + up * (rise - fall);
        if (grappling)
        {
            ropeLength = Mathf.MoveTowards(ropeLength, ropeTargetLength, grappleReelSpeed * dt);
            velocity = MovementMath.Rope(velocity, grappleAnchor - transform.position, ropeLength, grapplePull,
                grappleTension, dt);
        }

        rise = Mathf.Clamp(Vector3.Dot(velocity, up), -maxSpeed, maxSpeed);
        flat = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity, up), maxSpeed);

        // average of the speed before and after gravity: jump height does not depend on frame rate
        Vector3 motion = (flat + up * (rise + fall * 0.5f)) * dt;
        float stick = IsGrounded && !grappling
            ? (GROUND_STICK_SPEED + flat.magnitude * groundStickRatio) * dt
            : 0f;
        motion -= up * stick;

        Vector3 before = transform.position;
        CollisionFlags flags = controller.Move(motion);
        Vector3 moved = (transform.position - before) / dt;
        // walked off a ledge: take the stick back, so the player does not snap down
        if (stick > 0f && (flags & FloorFlag) == 0) controller.Move(up * stick);
        ResolveContacts(flags, flat, rise, up, moved);

        if (transform.position.y < RESPAWN_Y || (gravity < 0f && transform.position.y > invertedRespawnY)) Respawn();
    }

    public void StartGrapple(Vector3 anchor)
    {
        grappling = true;
        grappleAnchor = anchor;
        ropeLength = Vector3.Distance(transform.position, anchor);
        ropeTargetLength = ropeLength * GRAPPLE_ROPE_RATIO;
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
        slideBoostTimer = 0f;
        lastJumpedWall = null;
        eyeOffset = 0f;
        eyeVelocity = 0f;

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
        // on the rope the cut gravity would cancel the pull
        jumpCuttable = cuttable && !grappling;
    }

    private Vector3 MoveFlat(Vector3 flat, MoveInput input, bool crouchStarted, float dt)
    {
        Vector3 wishDir = Vector3.ProjectOnPlane(
            transform.TransformDirection(new Vector3(input.move.x, 0f, input.move.y)), Vector3.up).normalized;
        float wishSpeed = input.runHeld && !crouched ? runSpeed : walkSpeed;

        if (!IsGrounded || grappling)
        {
            IsSliding = false;
            // steering turns the velocity; it never adds speed above the run speed
            float limit = Mathf.Max(flat.magnitude, wishSpeed);
            return Vector3.ClampMagnitude(MovementMath.Accelerate(flat, wishDir, wishSpeed, airAccel, dt), limit);
        }

        float speed = flat.magnitude;

        // a slide starts on a crouch press or on landing crouched, and keeps its entry speed this frame
        if (crouched && (crouchStarted || justLanded) && speed > walkSpeed + SLIDE_MIN_OVERSPEED)
        {
            IsSliding = true;
            if (!crouchStarted || slideBoostTimer > 0f || speed >= slideBoost) return flat;
            slideBoostTimer = slideBoostCooldown;
            return flat.normalized * slideBoost;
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
        CollisionFlags floor = FloorFlag;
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
            wall = hit.collider;
            found = true;
        }
        return found;
    }

    // Returns true on the frame the crouch starts.
    private bool UpdateCrouch(bool held, Vector3 up)
    {
        if (held == crouched) return false;
        Vector3 offset = Vector3.zero;
        if (!held && !CanStand(up, out offset)) return false;

        crouched = held;
        Vector3 eye = cam != null ? cam.position : Vector3.zero;
        // the scale changes around the center, so move the center to keep the feet in place
        float shift = controller.height * standScale.y * (1f - CROUCH_SCALE) * 0.5f;
        transform.localScale = held ? standScale * CROUCH_SCALE : standScale;
        transform.position += up * (held ? -shift : shift) + offset;
        Physics.SyncTransforms();
        // keep the view where it was; ApplyCamera eases it to the new height
        if (cam != null) eyeOffset += Vector3.Dot(eye - cam.position, up);
        return held;
    }

    // offset: the small sideways step needed to stand, because a crouched player can be nearer to a wall
    private bool CanStand(Vector3 up, out Vector3 offset)
    {
        float standHeight = controller.height * standScale.y;
        float radius = WorldRadius() / CROUCH_SCALE;
        // the feet stay in place when the player stands up
        Vector3 feet = transform.TransformPoint(controller.center) - up * (standHeight * CROUCH_SCALE * 0.5f);
        float top = standHeight - radius;
        // starts above the step height, so the floor and walkable slopes do not count
        float bottom = Mathf.Min(controller.stepOffset + radius, top);

        offset = Vector3.zero;
        if (IsClear(feet + up * bottom, feet + up * top, radius)) return true;

        float step = radius * (1f - CROUCH_SCALE) + controller.skinWidth;
        foreach (Vector3 direction in STAND_DIRECTIONS)
        {
            offset = direction * step;
            if (IsClear(feet + offset + up * bottom, feet + offset + up * top, radius)) return true;
        }
        return false;
    }

    private bool IsClear(Vector3 bottom, Vector3 top, float radius)
    {
        foreach (Collider hit in Physics.OverlapCapsule(bottom, top, radius,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform)) return false;
        }
        return true;
    }

    private float WorldRadius()
    {
        Vector3 scale = transform.lossyScale;
        return controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
    }

    private void Rotation()
    {
        // local Y, so the roll of a gravity door is preserved
        float look = sensitivity * Settings.Current.sensitivity;
        transform.Rotate(0, Input.GetAxis("Mouse X") / 2 * look, 0);
        m_cameraX -= Input.GetAxis("Mouse Y") / 2 * look * (Settings.Current.invertY ? -1f : 1f);
        m_cameraX = Mathf.Clamp(m_cameraX, -90f, 90f);
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void ApplyCamera(float dt)
    {
        if (cam == null) return;

        // lean away from the wall
        float target = 0f;
        if (IsWallRunning) target = Vector3.Dot(wallNormal, cam.right) < 0f ? cameraTilt : -cameraTilt;
        tilt = Mathf.SmoothDamp(tilt, target, ref tiltVelocity, cameraTiltSmoothTime, Mathf.Infinity, dt);
        eyeOffset = Mathf.SmoothDamp(eyeOffset, 0f, ref eyeVelocity, crouchSmoothTime, Mathf.Infinity, dt);
        cam.localPosition = cameraHome;
        cam.position += Up * eyeOffset;
        cam.localRotation = Quaternion.Euler(m_cameraX, m_cameraYaw, tilt);
    }
}
