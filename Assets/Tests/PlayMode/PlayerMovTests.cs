using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerMovTests
{
    private const float DT = 0.02f;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private PlayerMov player;

    [SetUp]
    public void SetUp()
    {
        player = SpawnPlayer(new Vector3(0f, 1.2f, 0f));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    private PlayerMov SpawnPlayer(Vector3 position)
    {
        GameObject go = new GameObject("PlayerMovTest");
        spawned.Add(go);
        go.transform.position = position;
        go.AddComponent<CharacterController>();
        PlayerMov mov = go.AddComponent<PlayerMov>();
        mov.enabled = false;
        return mov;
    }

    private GameObject Box(Vector3 position, Vector3 size, string tag = "Untagged")
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spawned.Add(box);
        box.transform.position = position;
        box.transform.localScale = size;
        box.tag = tag;
        Physics.SyncTransforms();
        return box;
    }

    // top surface at y = 0
    private void Floor()
    {
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f), "floor");
    }

    private void Ticks(int count, MoveInput input = default)
    {
        for (int i = 0; i < count; i++) player.Tick(input, DT);
    }

    private void Land(MoveInput input = default)
    {
        for (int i = 0; i < 200 && !player.IsGrounded; i++) player.Tick(input, DT);
        Assert.IsTrue(player.IsGrounded, "Player did not land");
    }

    private float FlatSpeed()
    {
        return new Vector2(player.velocity.x, player.velocity.z).magnitude;
    }

    private static MoveInput Forward(bool run = false, bool crouch = false)
    {
        return new MoveInput { move = Vector2.up, runHeld = run, crouchHeld = crouch };
    }

    [Test]
    public void Landing_KeepsHorizontalSpeed()
    {
        Floor();
        player.velocity = new Vector3(0f, -5f, 40f);

        Land();
        Assert.AreEqual(40f, FlatSpeed(), 0.1f);

        Ticks(1);
        Assert.AreEqual(40f, FlatSpeed(), 0.1f, "The landing frame must not decelerate");

        Ticks(1);
        Assert.Less(FlatSpeed(), 39f, "Later frames without input must stop the player");
    }

    [Test]
    public void WallContact_KeepsSpeedAlongWall()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(1.5f, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        player.velocity = new Vector3(10f, 0f, 30f);

        Ticks(10);

        Assert.AreEqual(30f, player.velocity.z, 0.5f);
        Assert.Less(player.velocity.x, 1f);
    }

    [Test]
    public void Slide_EntrySpeedNotReducedOnFirstFrame()
    {
        Floor();
        Land();
        Ticks(30, Forward(run: true));
        Assert.AreEqual(player.runSpeed, FlatSpeed(), 0.5f);

        Ticks(1, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        Assert.AreEqual(player.slideBoost, FlatSpeed(), 0.1f);

        Ticks(10, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        Assert.AreEqual(player.slideBoost - player.slideDecel * DT * 10, FlatSpeed(), 0.5f);
    }

    [Test]
    public void ReleaseShiftWhileCrouched_ReturnsToWalk()
    {
        Floor();
        Land();
        Vector3 standScale = player.transform.localScale;
        Ticks(30, Forward(run: true));
        Ticks(5, Forward(run: true, crouch: true));
        Ticks(5, Forward(crouch: true));

        Ticks(150, Forward());

        Assert.AreEqual(player.walkSpeed, FlatSpeed(), 0.1f);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.IsTrue(player.IsGrounded);
    }

    [Test]
    public void DoubleJump_NoInput_KeepsSpeed()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        player.velocity = new Vector3(0f, -3f, 30f);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });

        Assert.AreEqual(30f, player.velocity.z, 0.01f);
        Assert.Greater(player.velocity.y, 9f);
    }

    [Test]
    public void WalkOffLedge_AllowsOneAirJump()
    {
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(4f, 1f, 4f), "floor");
        player.transform.position = new Vector3(0f, 1.2f, 0f);
        Land();
        for (int i = 0; i < 100 && player.IsGrounded; i++) Ticks(1, Forward());
        Assert.IsFalse(player.IsGrounded);
        Ticks(12, Forward());
        Assert.Less(player.velocity.y, 0f);

        MoveInput jump = new MoveInput { jumpPressed = true, jumpHeld = true };
        Ticks(1, jump);
        Assert.Greater(player.velocity.y, 9f);

        Ticks(10, new MoveInput { jumpHeld = true });
        float before = player.velocity.y;
        Ticks(1, jump);
        Assert.Less(player.velocity.y, before, "A second air jump must not fire");
    }

    [Test]
    public void Ceiling_ZeroesUpwardVelocity()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(0f, 52f, 0f), new Vector3(10f, 1f, 10f));
        player.velocity = Vector3.up * 20f;

        for (int i = 0; i < 10 && player.velocity.y > 0f; i++) Ticks(1);

        Assert.AreEqual(0f, player.velocity.y, 0.001f);
        Assert.IsFalse(player.IsGrounded);
    }

    [TestCase(1f)]
    [TestCase(-1f)]
    public void WallJump_AppliesOnce(float side)
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(1.2f * side, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        player.velocity = new Vector3(0f, 0f, 20f);
        Ticks(3, Forward());
        Assert.IsTrue(player.IsWallRunning);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });
        Assert.AreEqual(-side * player.wallJumpAway, player.velocity.x, 0.1f);
        float rise = player.velocity.y;
        Assert.Greater(rise, 9f);

        Ticks(5, new MoveInput { jumpHeld = true });
        Assert.AreEqual(-side * player.wallJumpAway, player.velocity.x, 0.1f);
        Assert.AreEqual(rise - player.gravity * DT * 5, player.velocity.y, 0.1f);
        Assert.IsFalse(player.IsWallRunning);
    }

    [Test]
    public void InvertedGravity_GroundedOnCeiling_JumpsDown()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(0f, 52f, 0f), new Vector3(100f, 1f, 100f), "inverse_floor");
        player.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        player.gravity = -20f;

        Land();
        Ticks(5);
        Assert.IsTrue(player.IsGrounded);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });
        Assert.Less(player.velocity.y, -9f);
        Assert.IsFalse(player.IsGrounded);
        Assert.AreEqual(180f, player.transform.eulerAngles.z, 0.1f);
    }

    [Test]
    public void JumpHeight_SameAt20And240Fps()
    {
        Floor();
        float low = JumpHeight(20);
        float high = JumpHeight(240);

        Assert.AreEqual(2.5f, high, 0.125f);
        Assert.AreEqual(high, low, high * 0.05f);
    }

    private float JumpHeight(int fps)
    {
        float dt = 1f / fps;
        player = SpawnPlayer(new Vector3(fps * 0.1f, 1.2f, 0f));
        Land();
        for (int i = 0; i < 5; i++) player.Tick(default, dt);
        float start = player.transform.position.y;
        float top = start;

        player.Tick(new MoveInput { jumpPressed = true, jumpHeld = true }, dt);
        for (int i = 0; i < fps; i++)
        {
            top = Mathf.Max(top, player.transform.position.y);
            player.Tick(new MoveInput { jumpHeld = true }, dt);
        }
        return top - start;
    }

    [Test]
    public void Respawn_ClearsAllState()
    {
        float baseGravity = player.gravity;
        Floor();
        Vector3 standScale = player.transform.localScale;
        Land();
        Ticks(30, Forward(run: true));
        Ticks(2, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        player.StartGrapple(player.transform.position + Vector3.up * 20f);
        player.gravity = -20f;
        player.transform.rotation = Quaternion.Euler(0f, 90f, 180f);
        player.SpawnPoint = new Vector3(5f, 60f, 5f);

        player.Respawn();

        Assert.AreEqual(player.SpawnPoint, player.transform.position);
        Assert.AreEqual(Vector3.zero, player.velocity);
        Assert.AreEqual(baseGravity, player.gravity);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), player.transform.rotation), 0.1f);
        Assert.IsFalse(player.IsGrounded || player.IsSliding || player.IsWallRunning);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);

        Ticks(5);
        Assert.AreEqual(0f, FlatSpeed(), 0.001f);
        Assert.AreEqual(-player.gravity * DT * 5, player.velocity.y, 0.01f, "Only gravity may act: the rope must be gone");
    }

    // surface passes through (0, 50, 0); a positive pitch goes down towards +z
    private void Slope(float pitch)
    {
        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
        GameObject slope = Box(new Vector3(0f, 50f, 0f) - rotation * Vector3.up * 0.5f, new Vector3(50f, 1f, 200f), "floor");
        slope.transform.rotation = rotation;
        Physics.SyncTransforms();
        player.transform.position = new Vector3(0f, 51.5f, 0f);
    }

    private void Place(Vector3 position, Vector3 velocity)
    {
        player.transform.position = position;
        player.velocity = velocity;
    }

    private static readonly MoveInput JumpPress = new MoveInput { jumpPressed = true, jumpHeld = true };

    [Test]
    public void SlideBoost_HasCooldown()
    {
        Floor();
        Land();
        Ticks(30, Forward(run: true));
        Ticks(1, Forward(run: true, crouch: true));
        Assert.AreEqual(player.slideBoost, FlatSpeed(), 0.1f);

        Ticks(5, Forward(run: true));
        float before = FlatSpeed();
        Ticks(1, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        Assert.AreEqual(before, FlatSpeed(), 0.1f, "No boost inside the cooldown");

        Ticks(Mathf.CeilToInt(player.slideBoostCooldown / DT), Forward(run: true));
        Ticks(1, Forward(run: true, crouch: true));
        Assert.AreEqual(player.slideBoost, FlatSpeed(), 0.1f, "The boost must come back");
    }

    [Test]
    public void WallJump_SameWallRefusedUntilOtherWallOrGround()
    {
        Box(new Vector3(1.2f, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        Box(new Vector3(-21.2f, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        Box(new Vector3(-10f, 49.5f, 0f), new Vector3(4f, 1f, 4f), "floor");
        Vector3 first = new Vector3(0f, 50f, 0f);
        Vector3 fall = new Vector3(0f, -3f, 20f);

        Place(first, fall);
        Ticks(1, JumpPress);
        Assert.AreEqual(-player.wallJumpAway, player.velocity.x, 0.1f);

        Place(first, fall);
        Ticks(1, JumpPress);
        Assert.AreEqual(0f, player.velocity.x, 0.1f, "Only the air jump is left");
        Assert.Greater(player.velocity.y, 9f);

        Place(first, fall);
        Ticks(1, JumpPress);
        Assert.Less(player.velocity.y, 0f, "The same wall must not refill the air jump");

        // a new wall unlocks the first one
        Place(new Vector3(-20f, 50f, 0f), fall);
        Ticks(1);
        Place(first, fall);
        Ticks(1, JumpPress);
        Assert.AreEqual(-player.wallJumpAway, player.velocity.x, 0.1f);

        // so does the ground
        Place(new Vector3(-10f, 51.2f, 0f), Vector3.zero);
        Land();
        Ticks(1);
        Place(new Vector3(-10f, 60f, 0f), Vector3.zero);
        Ticks(10); // longer than the coyote time
        Place(first, fall);
        Ticks(1, JumpPress);
        Assert.AreEqual(-player.wallJumpAway, player.velocity.x, 0.1f);
    }

    [Test]
    public void JumpDuringGrapple_KeepsNormalGravity()
    {
        Place(new Vector3(0f, 50f, 0f), Vector3.zero);
        player.StartGrapple(new Vector3(0f, 80f, 0f));
        Ticks(1, JumpPress);

        float before = player.velocity.y;
        Ticks(1);
        Assert.AreEqual((player.grapplePull - player.gravity) * DT, player.velocity.y - before, 0.01f);

        player.StopGrapple();
        before = player.velocity.y;
        Ticks(1);
        Assert.AreEqual(-player.gravity * DT, player.velocity.y - before, 0.01f);
    }

    [Test]
    public void JumpCut_EndsOnceFalling()
    {
        Place(new Vector3(0f, 50f, 0f), Vector3.zero);
        Ticks(1, JumpPress);
        Ticks(40, new MoveInput { jumpHeld = true });
        Assert.Less(player.velocity.y, 0f);

        player.velocity = Vector3.up * 20f; // thrown up by something that is not a jump
        Ticks(1);
        Assert.AreEqual(20f - player.gravity * DT, player.velocity.y, 0.01f);
    }

    // faces 0.4 from the player: outside the crouched radius (0.25), inside the standing radius (0.5)
    private void CrouchBetween(params Vector3[] wallDirections)
    {
        Floor();
        Land();
        Ticks(3, new MoveInput { crouchHeld = true });
        foreach (Vector3 direction in wallDirections)
            Box(direction * 0.9f + Vector3.up * 1.5f, new Vector3(1f, 3f, 1f) + (direction.x != 0f ? Vector3.forward : Vector3.right) * 4f);
    }

    [Test]
    public void Uncrouch_NextToWall_StepsAwayAndStands()
    {
        Vector3 standScale = player.transform.localScale;
        CrouchBetween(Vector3.right);

        Ticks(1);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.AreEqual(-0.33f, player.transform.position.x, 0.02f);
        Assert.AreEqual(0f, player.transform.position.z, 0.02f);

        Ticks(3);
        Assert.IsTrue(player.IsGrounded);
    }

    [Test]
    public void Uncrouch_InCorner_StepsAwayFromBothWalls()
    {
        Vector3 standScale = player.transform.localScale;
        CrouchBetween(Vector3.right, Vector3.forward);

        Ticks(1);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.Less(player.transform.position.x, -0.1f);
        Assert.Less(player.transform.position.z, -0.1f);
    }

    [Test]
    public void Uncrouch_BlockedInNarrowGap()
    {
        Vector3 standScale = player.transform.localScale;
        CrouchBetween(Vector3.right, Vector3.left);

        Ticks(3);
        Assert.AreNotEqual(standScale, player.transform.localScale);
        Assert.AreEqual(0f, player.transform.position.x, 0.02f);
    }

    [Test]
    public void Uncrouch_BlockedByCeiling()
    {
        Vector3 standScale = player.transform.localScale;
        CrouchBetween();
        GameObject ceiling = Box(new Vector3(0f, 2f, 0f), new Vector3(10f, 1f, 10f)); // underside at 1.5

        Ticks(3);
        Assert.AreNotEqual(standScale, player.transform.localScale);

        ceiling.transform.position += Vector3.up * 10f;
        Ticks(1);
        Assert.AreEqual(standScale, player.transform.localScale);
    }

    [Test]
    public void Uncrouch_BlockedByColliderAlreadyOverlapping()
    {
        Floor();
        Land();
        Vector3 standScale = player.transform.localScale;
        Ticks(3, new MoveInput { crouchHeld = true });
        Box(player.transform.position + Vector3.up * 0.6f, new Vector3(1f, 0.9f, 1f));

        Ticks(1);
        Assert.AreNotEqual(standScale, player.transform.localScale);
    }

    [Test]
    public void Uncrouch_WorksOnSlope()
    {
        Slope(40f);
        Land();
        Vector3 standScale = player.transform.localScale;
        Ticks(5, new MoveInput { crouchHeld = true });
        Assert.AreNotEqual(standScale, player.transform.localScale);

        Ticks(1);
        Assert.AreEqual(standScale, player.transform.localScale);
    }

    // the step away from the wall goes up or down the slope
    [TestCase(1f)]
    [TestCase(-1f)]
    public void Uncrouch_NextToWallOnSlope_StaysOnFloor(float side)
    {
        Slope(40f);
        Land();
        Vector3 standScale = player.transform.localScale;
        Ticks(5, new MoveInput { crouchHeld = true });
        Vector3 start = player.transform.position;
        Box(start + new Vector3(0f, 1f, side * 0.9f), new Vector3(5f, 3f, 1f));

        Ticks(1);
        Assert.AreEqual(standScale, player.transform.localScale);
        Ticks(20);
        Assert.IsTrue(player.IsGrounded);
        Assert.Less(Vector3.Distance(start, player.transform.position), 1.5f);
    }

    [Test]
    public void InvertedGravity_RespawnsAboveKillHeight()
    {
        float baseGravity = player.gravity;
        player.SpawnPoint = new Vector3(5f, 60f, 5f);
        Vector3 high = new Vector3(0f, player.invertedRespawnY + 1f, 0f);

        Place(high, Vector3.zero);
        Ticks(1);
        Assert.Greater(player.transform.position.y, player.invertedRespawnY, "Normal gravity has no upper limit");

        player.gravity = -20f;
        Ticks(1);
        Assert.AreEqual(player.SpawnPoint, player.transform.position);
        Assert.AreEqual(baseGravity, player.gravity);
    }

    [TestCase(30f)]
    [TestCase(-30f)]
    public void RunOnSlope_StaysGrounded(float pitch)
    {
        Slope(pitch);
        Land();
        for (int i = 0; i < 60; i++)
        {
            Ticks(1, Forward(run: true));
            Assert.IsTrue(player.IsGrounded, "Lost the floor on tick " + i);
        }
        // the controller costs about 1 unit of speed uphill
        Assert.AreEqual(player.runSpeed, FlatSpeed(), 1.5f);
    }

    [Test]
    public void RunOffLedge_DoesNotSnapDown()
    {
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f), "floor");
        Land();
        float before = 0f;
        for (int i = 0; i < 100 && player.IsGrounded; i++)
        {
            before = player.transform.position.y;
            Ticks(1, Forward(run: true));
        }
        Assert.IsFalse(player.IsGrounded);
        Assert.AreEqual(before, player.transform.position.y, 0.1f);
    }

    [Test]
    public void Grapple_KeepsOutwardSpeedAtAttach()
    {
        Place(new Vector3(0f, 50f, 0f), new Vector3(0f, 0f, -20f));
        player.StartGrapple(new Vector3(0f, 50f, 20f));

        Ticks(1);
        Assert.Less(player.velocity.z, -10f, "The rope must not delete the speed in one tick");

        Ticks(30);
        Assert.Greater(player.velocity.z, 0f);
    }

    [TestCase(0f, -5f)]
    [TestCase(100f, 0f)]
    public void Grapple_RopeStartsFullAndReelsIn(float reelSpeed, float expected)
    {
        player.gravity = 0f;
        player.grapplePull = 0f;
        player.grappleTension = 10000f;
        player.grappleReelSpeed = reelSpeed;
        Place(new Vector3(0f, 50f, 0f), Vector3.zero);
        player.StartGrapple(new Vector3(0f, 50f, 20f));

        // 18 from the anchor: slack at the full length of 20, taut at the reeled length of 16
        Place(new Vector3(0f, 50f, 2f), new Vector3(0f, 0f, -5f));
        Ticks(5);

        Assert.AreEqual(expected, player.velocity.z, 0.01f);
    }

    [Test]
    public void WallRun_DampsFallSpeed()
    {
        Box(new Vector3(1.2f, 50f, 0f), new Vector3(1f, 400f, 200f), "wall_x");
        Place(new Vector3(0f, 150f, 0f), new Vector3(0f, -50f, 20f));

        Ticks(1, Forward());
        Assert.IsTrue(player.IsWallRunning);
        Assert.Less(player.velocity.y, -45f, "The fall must not snap to the limit");

        Ticks(60, Forward());
        Assert.IsTrue(player.IsWallRunning);
        Assert.AreEqual(-player.wallRunMaxFallSpeed, player.velocity.y, 0.5f);
    }

    [Test]
    public void CameraTilt_MovesTowardTarget()
    {
        GameObject go = new GameObject("PlayerMovTest", typeof(CharacterController));
        spawned.Add(go);
        Transform cam = new GameObject("Cam", typeof(Camera)).transform;
        cam.SetParent(go.transform, false);
        player = go.AddComponent<PlayerMov>();
        player.enabled = false;
        Box(new Vector3(1.2f, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        Place(new Vector3(0f, 50f, 0f), new Vector3(0f, 0f, 20f));
        Ticks(1, Forward());
        Assert.IsTrue(player.IsWallRunning);

        player.SendMessage("ApplyCamera", DT);
        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, cam.localEulerAngles.z)), 1f, "The tilt must ease in");

        for (int i = 0; i < 100; i++) player.SendMessage("ApplyCamera", DT);
        Assert.AreEqual(player.cameraTilt, Mathf.Abs(Mathf.DeltaAngle(0f, cam.localEulerAngles.z)), 0.05f);
    }

    [Test]
    public void HeadOnWall_StopsSpeedIntoWall()
    {
        Box(new Vector3(0f, 50f, 2f), new Vector3(10f, 40f, 1f));
        Place(new Vector3(0f, 50f, 0f), new Vector3(0f, 0f, 30f));

        Ticks(6);

        Assert.Less(player.velocity.z, 1f);
    }

    [Test]
    public void AirSteering_TurnsWithoutAddingSpeed()
    {
        Place(new Vector3(0f, 150f, 0f), new Vector3(0f, 0f, 30f));

        Ticks(30, new MoveInput { move = Vector2.right, runHeld = true });

        Assert.AreEqual(30f, FlatSpeed(), 0.1f);
        Assert.Greater(player.velocity.x, 20f);
    }

    [Test]
    public void Crouch_CameraEasesDown()
    {
        GameObject go = new GameObject("PlayerMovTest", typeof(CharacterController));
        spawned.Add(go);
        go.transform.position = new Vector3(20f, 1.2f, 0f);
        Transform cam = new GameObject("Cam", typeof(Camera)).transform;
        cam.SetParent(go.transform, false);
        cam.localPosition = new Vector3(0f, 0.5f, 0f);
        player = go.AddComponent<PlayerMov>();
        player.enabled = false;
        Floor();
        Land();
        float standing = cam.position.y;

        Ticks(1, new MoveInput { crouchHeld = true });
        player.SendMessage("ApplyCamera", DT);
        Assert.AreEqual(standing, cam.position.y, 0.3f, "The view must not snap down");

        for (int i = 0; i < 100; i++) player.SendMessage("ApplyCamera", DT);
        Assert.AreEqual(go.transform.TransformPoint(0f, 0.5f, 0f).y, cam.position.y, 0.01f);
    }
}
